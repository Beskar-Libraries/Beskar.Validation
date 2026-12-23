using Beskar.Localization.Contracts.Interfaces;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Localization.Localizers;
using Beskar.Validation.Localization.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Validation.Localization.DependencyInjection;

/// <summary>
/// C# 14 <see cref="BeskarValidationBuilder"/> extensions wiring <c>Beskar.Localization</c> catalogs into <c>Beskar.Validation</c>.
/// </summary>
public static class BeskarValidationLocalizationExtensions
{
   extension(BeskarValidationBuilder builder)
   {
      /// <summary>Registers <see cref="CatalogValidationLocalizer"/> backed by <see cref="ILocalizationFormatter"/> and optional <see cref="ILocalizationContextAccessor"/>.</summary>
      public BeskarValidationBuilder UseBeskarLocalization(
         Action<ValidationLocalizationOptions>? configure = null,
         IValidationLocalizer? fallback = null)
      {
         ArgumentNullException.ThrowIfNull(builder);

         var options = new ValidationLocalizationOptions();
         configure?.Invoke(options);

         builder.Services.Replace(ServiceDescriptor.Singleton(options));
         builder.Services.Replace(ServiceDescriptor.Singleton<IValidationLocalizer>(sp =>
            new CatalogValidationLocalizer(
               sp.GetRequiredService<ILocalizationFormatter>(),
               sp.GetService<ILocalizationContextAccessor>(),
               sp.GetService<ValidationLocalizationOptions>(),
               fallback)));

         return builder;
      }
   }
}
