using System.Buffers;
using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Beskar.Memory.Pools;
using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Http;

/// <summary>
/// Zero-reflection ASP.NET Core extensions streaming RFC 7807 / RFC 9457 validation responses directly into <c>HttpResponse.BodyWriter</c>.
/// </summary>
public static class ValidationHttpExtensions
{
   internal const string ProblemJsonContentType = "application/problem+json; charset=utf-8";

   private static readonly AspNetValidationOptions DefaultOptions = new();

   private static readonly ObjectPool<PooledProblemBufferWriter> BufferPool = new(new ObjectPoolOptions<PooledProblemBufferWriter>
   {
      FactoryFunc = static () => new PooledProblemBufferWriter(512),
      ReturnFunc = static writer =>
      {
         writer.Reset();
         return true;
      },
      MaxSize = 64,
      InitialSize = 0
   });

   extension(HttpContext http)
   {
      /// <summary>Writes RFC 7807 / RFC 9457 JSON directly from a <see cref="PooledValidationResult"/> without intermediate dictionary allocations.</summary>
      public Task WriteValidationProblemAsync(
         in PooledValidationResult result,
         AspNetValidationOptions? options = null,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(http);

         return WriteProblemBytesAsync(http, result.Errors, result.IsTruncated, result.WarningsPromotedToErrors, options, ct);
      }

      /// <summary>Writes RFC 7807 / RFC 9457 JSON directly from an immutable <see cref="ValidationFailure"/>.</summary>
      public Task WriteValidationProblemAsync(
         ValidationFailure failure,
         AspNetValidationOptions? options = null,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(http);
         ArgumentNullException.ThrowIfNull(failure);

         return WriteProblemBytesAsync(http, failure.AsSpan(), failure.IsTruncated, failure.WarningsPromotedToErrors, options, ct);
      }

      /// <summary>Deserializes a JSON request body via AOT <paramref name="jsonTypeInfo"/>, runs synchronous and async validation, and writes RFC 7807 / RFC 9457 JSON automatically on failure.</summary>
      public async ValueTask<(bool IsValid, T? Value)> TryReadAndValidateJsonAsync<T>(
         JsonTypeInfo<T> jsonTypeInfo,
         ValidationOptions validationOptions = default,
         AspNetValidationOptions? aspNetOptions = null,
         CancellationToken ct = default)
         where T : IStaticValidatable<T>
      {
         ArgumentNullException.ThrowIfNull(http);
         ArgumentNullException.ThrowIfNull(jsonTypeInfo);

         var services = http.RequestServices;
         var effectiveAspNet = aspNetOptions ?? services?.GetService<AspNetValidationOptions>();
         var localizer = services?.GetService<IValidationLocalizer>();
         var observer = services?.GetService<IValidationObserver>();
         var effectiveOpts = ValidationHttpHelper.ResolveValidationOptions<T>(http, effectiveAspNet, in validationOptions);
         T? model;

         try
         {
            model = await JsonSerializer.DeserializeAsync(http.Request.Body, jsonTypeInfo, ct).ConfigureAwait(false);
         }
         catch (JsonException ex)
         {
            var defaultMessage = effectiveAspNet?.ExposeJsonExceptionDetails == true
               ? $"Request JSON payload could not be parsed: {ex.Message}"
               : "Request JSON payload is malformed.";

            var failure = ValidationHttpHelper.CreateLocalizedFailure(
               localizer,
               observer,
               typeof(T).Name,
               effectiveOpts.Language ?? string.Empty,
               "validation.json.malformed",
               defaultMessage);

            await http.WriteValidationProblemAsync(failure, effectiveAspNet, ct).ConfigureAwait(false);
            return (false, default);
         }

         if (model is null)
         {
            var failure = ValidationHttpHelper.CreateLocalizedFailure(
               localizer,
               observer,
               typeof(T).Name,
               effectiveOpts.Language ?? string.Empty,
               ValidationErrorCodes.NullInstance,
               "Request body cannot be null.");

            await http.WriteValidationProblemAsync(failure, effectiveAspNet, ct).ConfigureAwait(false);
            return (false, default);
         }

         using (var result = ValidationRunner.Validate(in model, in effectiveOpts, localizer))
         {
            if (result.IsInvalid)
            {
               ValidationHttpHelper.NotifyObserver(observer, typeof(T).Name, in result);
               await http.WriteValidationProblemAsync(in result, effectiveAspNet, ct).ConfigureAwait(false);
               return (false, default);
            }
         }

         if (model is IAsyncCustomValidatable asyncValidatable)
         {
            var asyncCtx = new AsyncValidationContext(in effectiveOpts, localizer, services);
            PooledValidationResult asyncResult;

            try
            {
               await asyncValidatable.ValidateCustomAsync(asyncCtx, ct).ConfigureAwait(false);
               asyncResult = asyncCtx.Complete();
            }
            catch
            {
               asyncCtx.Abort();
               throw;
            }

            using (asyncResult)
            {
               if (asyncResult.IsInvalid)
               {
                  ValidationHttpHelper.NotifyObserver(observer, typeof(T).Name, in asyncResult);
                  await http.WriteValidationProblemAsync(in asyncResult, effectiveAspNet, ct).ConfigureAwait(false);
                  return (false, default);
               }
            }
         }

         return (true, model);
      }
   }

   internal static Task WriteProblemBytesAsync(
      HttpContext http,
      ReadOnlySpan<ValidationError> errors,
      bool isTruncated,
      bool warningsPromotedToErrors,
      AspNetValidationOptions? options,
      CancellationToken ct)
   {
      if (http.Response.HasStarted)
      {
         return Task.CompletedTask;
      }

      var effectiveOptions = options
         ?? http.RequestServices?.GetService<AspNetValidationOptions>()
         ?? DefaultOptions;

      var problemOptions = effectiveOptions.BuildProblemOptions(http);

      if (warningsPromotedToErrors && !problemOptions.IncludeWarnings)
      {
         problemOptions = problemOptions with { IncludeWarnings = true };
      }

      var buffer = BufferPool.Get(factoryFunc: null);

      try
      {
         ValidationProblemDetails.WriteErrorsJson(buffer, errors, isTruncated, in problemOptions);

         var written = buffer.WrittenSpan;
         http.Response.StatusCode = problemOptions.EffectiveStatus;
         http.Response.ContentType = ProblemJsonContentType;
         http.Response.ContentLength = written.Length;

         http.Response.BodyWriter.Write(written);
      }
      finally
      {
         BufferPool.Return(buffer);
      }

      return FlushAsync(http.Response.BodyWriter, ct);
   }

   private static async Task FlushAsync(PipeWriter writer, CancellationToken ct)
   {
      await writer.FlushAsync(ct).ConfigureAwait(false);
   }
}
