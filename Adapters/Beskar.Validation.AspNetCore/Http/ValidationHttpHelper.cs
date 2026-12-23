using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Http;

/// <summary>
/// Internal helper resolving per-request <see cref="ValidationOptions"/> and safely notifying observers for HTTP endpoints.
/// </summary>
internal static class ValidationHttpHelper
{
   /// <summary>Resolves effective <see cref="ValidationOptions"/> incorporating DI clock and optional <c>Accept-Language</c> negotiation.</summary>
   public static ValidationOptions ResolveValidationOptions(
      HttpContext httpContext,
      AspNetValidationOptions? aspNetOptions,
      in ValidationOptions explicitOptions = default)
   {
      var effective = explicitOptions == default
         ? aspNetOptions?.ValidationOptions ?? ValidationOptions.Default
         : explicitOptions;

      if (effective.TimeProvider is null && httpContext.RequestServices?.GetService<TimeProvider>() is { } clock)
      {
         effective = effective with { TimeProvider = clock };
      }

      if (string.IsNullOrWhiteSpace(effective.Language)
         && (aspNetOptions?.NegotiateAcceptLanguage ?? true)
         && AspNetValidationOptions.TryExtractPrimaryLanguage(httpContext) is { } negotiatedLang)
      {
         effective = effective with { Language = negotiatedLang };
      }

      return effective;
   }

   /// <summary>Safely notifies <paramref name="observer"/> of a validation failure, shielding the HTTP pipeline from observer exceptions.</summary>
   public static void NotifyObserver(
      IValidationObserver? observer,
      string modelName,
      in PooledValidationResult result)
   {
      if (observer is null)
      {
         return;
      }

      try
      {
         observer.OnValidationFailed(modelName, result.Errors, result.IsTruncated);
      }
      catch
      {
         // ignored
      }
   }
}
