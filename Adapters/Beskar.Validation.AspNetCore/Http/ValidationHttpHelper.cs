using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Http;

/// <summary>
/// Internal helper resolving per-request <see cref="ValidationOptions"/> and safely notifying observers for HTTP endpoints.
/// </summary>
internal static class ValidationHttpHelper
{
   /// <summary>Resolves effective <see cref="ValidationOptions"/> incorporating DI defaults, ASP.NET options, explicit overrides, clock, <c>Accept-Language</c>, and model defaults.</summary>
   public static ValidationOptions ResolveValidationOptions<T>(
      HttpContext httpContext,
      AspNetValidationOptions? aspNetOptions,
      in ValidationOptions explicitOptions = default)
      where T : IStaticValidatable<T>
   {
      var services = httpContext.RequestServices;
      var effective = services is not null
         ? services.GetBeskarValidationDefaults()
         : ValidationOptions.Default;

      if (aspNetOptions is { HasExplicitValidationOptions: true })
      {
         effective = effective.MergeWith(aspNetOptions.ValidationOptions);
      }

      if (explicitOptions != default)
      {
         effective = effective.MergeWith(in explicitOptions);
      }

      if (effective.TimeProvider is null && services?.GetService<TimeProvider>() is { } clock)
      {
         effective = effective with { TimeProvider = clock };
      }

      if (string.IsNullOrWhiteSpace(effective.Language)
         && (aspNetOptions?.NegotiateAcceptLanguage ?? true)
         && AspNetValidationOptions.TryExtractPrimaryLanguage(httpContext) is { } negotiatedLang)
      {
         effective = effective with { Language = negotiatedLang };
      }

      return effective.WithModelDefaults<T>();
   }

   /// <summary>Creates a localized single-error <see cref="ValidationFailure"/> and safely notifies <paramref name="observer"/>.</summary>
   public static ValidationFailure CreateLocalizedFailure(
      IValidationLocalizer? localizer,
      IValidationObserver? observer,
      string modelName,
      string language,
      string code,
      string defaultMessage)
   {
      var message = defaultMessage;

      if (localizer is not null)
      {
         var args = default(ValidationMessageArgs);
         message = localizer.Format(language, code, defaultMessage, in args) ?? defaultMessage;
      }

      var error = new ValidationError(string.Empty, code, message);
      var failure = new ValidationFailure(in error);

      NotifyObserver(observer, modelName, failure.AsSpan(), failure.IsTruncated);
      return failure;
   }

   /// <summary>Safely notifies <paramref name="observer"/> of a validation failure, shielding the HTTP pipeline from observer exceptions.</summary>
   public static void NotifyObserver(
      IValidationObserver? observer,
      string modelName,
      in PooledValidationResult result)
      => NotifyObserver(observer, modelName, result.Errors, result.IsTruncated);

   /// <summary>Safely notifies <paramref name="observer"/> of validation errors, shielding the HTTP pipeline from observer exceptions.</summary>
   public static void NotifyObserver(
      IValidationObserver? observer,
      string modelName,
      ReadOnlySpan<ValidationError> errors,
      bool isTruncated)
   {
      if (observer is null)
      {
         return;
      }

      try
      {
         observer.OnValidationFailed(modelName, errors, isTruncated);
      }
      catch
      {
         // ignored
      }
   }
}
