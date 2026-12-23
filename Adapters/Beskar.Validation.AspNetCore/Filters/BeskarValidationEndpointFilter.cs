using Beskar.Validation.AspNetCore.Http;
using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Filters;

/// <summary>
/// Zero-reflection Minimal API <see cref="IEndpointFilter"/> validating bound <typeparamref name="TRequest"/> arguments and returning RFC 7807 / RFC 9457 JSON on failure.
/// </summary>
public sealed class BeskarValidationEndpointFilter<TRequest> : IEndpointFilter
   where TRequest : IStaticValidatable<TRequest>
{
   private static readonly string ModelName = typeof(TRequest).Name;

   private readonly AspNetValidationOptions? _options;

   /// <summary>Initializes a new <see cref="BeskarValidationEndpointFilter{TRequest}"/>.</summary>
   public BeskarValidationEndpointFilter(AspNetValidationOptions? options = null)
      => _options = options;

   /// <inheritdoc />
   public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(next);

      var args = context.Arguments;
      var found = false;
      var hasNullArg = false;
      TRequest? request = default;

      for (var i = 0; i < args.Count; i++)
      {
         var arg = args[i];

         if (arg is TRequest typed)
         {
            request = typed;
            found = true;
            break;
         }

         if (arg is null)
         {
            hasNullArg = true;
         }
      }

      var services = context.HttpContext.RequestServices;
      var effectiveAspNet = _options ?? services?.GetService<AspNetValidationOptions>();

      if (!found)
      {
         if (!typeof(TRequest).IsValueType && hasNullArg && (effectiveAspNet?.RejectNullBody ?? true))
         {
            var nullError = new ValidationError(
               string.Empty,
               ValidationErrorCodes.NullInstance,
               "Request body cannot be null.");

            return new ValidationProblemResult(new ValidationFailure(in nullError), effectiveAspNet);
         }

         return await next(context).ConfigureAwait(false);
      }

      var validationOptions = ValidationHttpHelper.ResolveValidationOptions(context.HttpContext, effectiveAspNet);
      var localizer = services?.GetService<IValidationLocalizer>();
      var observer = services?.GetService<IValidationObserver>();

      using (var result = ValidationRunner.Validate(in request!, in validationOptions, localizer))
      {
         if (result.IsInvalid)
         {
            ValidationHttpHelper.NotifyObserver(observer, ModelName, in result);
            return new ValidationProblemResult(result.ToFailure(), effectiveAspNet);
         }
      }

      if (request is IAsyncCustomValidatable asyncValidatable)
      {
         var asyncCtx = new AsyncValidationContext(in validationOptions, localizer, services);
         PooledValidationResult asyncResult;

         try
         {
            await asyncValidatable.ValidateCustomAsync(asyncCtx, context.HttpContext.RequestAborted).ConfigureAwait(false);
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
               ValidationHttpHelper.NotifyObserver(observer, ModelName, in asyncResult);
               return new ValidationProblemResult(asyncResult.ToFailure(), effectiveAspNet);
            }
         }
      }

      return await next(context).ConfigureAwait(false);
   }
}
