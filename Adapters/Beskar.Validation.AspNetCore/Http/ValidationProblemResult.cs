using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;

namespace Beskar.Validation.AspNetCore.Http;

/// <summary>
/// NativeAOT-safe Minimal API <see cref="IResult"/> streaming an RFC 7807 / RFC 9457 validation problem response.
/// </summary>
public sealed class ValidationProblemResult : IResult, IStatusCodeHttpResult, IContentTypeHttpResult
{
   private readonly ValidationFailure _failure;
   private readonly AspNetValidationOptions? _options;

   /// <summary>Initializes a new <see cref="ValidationProblemResult"/>.</summary>
   public ValidationProblemResult(ValidationFailure failure, AspNetValidationOptions? options = null)
   {
      ArgumentNullException.ThrowIfNull(failure);

      _failure = failure;
      _options = options;
   }

   /// <summary>Underlying immutable validation failure.</summary>
   public ValidationFailure Failure => _failure;

   /// <inheritdoc />
   public int? StatusCode => _options is { DefaultStatusCode: > 0 }
      ? _options.DefaultStatusCode
      : StatusCodes.Status400BadRequest;

   /// <inheritdoc />
   public string? ContentType => ValidationHttpExtensions.ProblemJsonContentType;

   /// <inheritdoc />
   public Task ExecuteAsync(HttpContext httpContext)
   {
      ArgumentNullException.ThrowIfNull(httpContext);
      return httpContext.WriteValidationProblemAsync(_failure, _options, httpContext.RequestAborted);
   }
}
