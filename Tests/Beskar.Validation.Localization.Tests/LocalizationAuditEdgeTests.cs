using Beskar.Localization.Contracts.Interfaces;
using Beskar.Localization.Contracts.Models;
using Beskar.Localization.DependencyInjection;
using Beskar.Localization.Runtime;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization;
using Beskar.Validation.Localization.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Localization.Tests;

public sealed class LocalizationAuditEdgeTests
{
   [Test]
   public async Task MissingCatalogKeyForwardsResolvedAmbientLocaleToFallbackLocalizer()
   {
      var fallback = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["en"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.Pattern] = "EN fallback pattern error"
         },
         ["de"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.Pattern] = "DE Fallback Musterfehler"
         }
      });

      var services = new ServiceCollection();
      services
         .AddBeskarLocalization()
         .AddCatalog(TestValidationCatalog.Instance);

      services
         .AddBeskarValidation()
         .UseBeskarLocalization(fallback: fallback)
         .AddGeneratedValidators();

      await using var provider = services.BuildServiceProvider();
      var accessor = provider.GetRequiredService<ILocalizationContextAccessor>();
      var validator = provider.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var model = new LocalizedSignupModel(
         Email: "ok@beskar.dev",
         ConfirmEmail: "ok@beskar.dev",
         Tag: "ok",
         DisplayName: "Valid Name",
         Slug: "valid-slug",
         Seats: 10,
         UnmappedCode: "invalid-123");

      using (accessor.Push(new LocalizationContext(LocaleTag.Parse("de-DE"))))
      {
         using var result = validator.Validate(in model);

         await Assert.That(result.IsInvalid).IsTrue();
         await Assert.That(result.FirstError.Message).IsEqualTo("DE Fallback Musterfehler");
      }
   }
}
