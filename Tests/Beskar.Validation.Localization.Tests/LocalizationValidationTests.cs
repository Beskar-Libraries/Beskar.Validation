using Beskar.Localization.Contracts.Enums;
using Beskar.Localization.Contracts.Interfaces;
using Beskar.Localization.Contracts.Models;
using Beskar.Localization.DependencyInjection;
using Beskar.Localization.Runtime;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization.DependencyInjection;
using Beskar.Validation.Localization.Localizers;
using Beskar.Validation.Localization.Options;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Localization.Tests;

public sealed class LocalizationValidationTests
{
   [Test]
   public async Task FormatsEnglishSingularPluralLocalizedFieldNamesAndTargetProperty()
   {
      await using var provider = BuildProvider();
      var validator = provider.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var model = CreateInvalidModel();

      using var result = validator.Validate(in model, new ValidationOptions { Language = "en" });

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Email)))
         .IsEqualTo("Email address must be a valid email address.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.ConfirmEmail)))
         .IsEqualTo("Confirmation email must match Email address.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Tag)))
         .IsEqualTo("Tag must have at least 1 character.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.DisplayName)))
         .IsEqualTo("Display name must have at least 4 characters.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Seats)))
         .IsEqualTo("Seat count must be between 1 and 500.");
   }

   [Test]
   public async Task FormatsGermanRegionFallbackAndLocalizedFieldNames()
   {
      await using var provider = BuildProvider();
      var validator = provider.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var model = CreateInvalidModel();

      using var result = validator.Validate(in model, new ValidationOptions { Language = "de-DE" });

      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Email)))
         .IsEqualTo("E-Mail-Adresse muss eine gueltige E-Mail-Adresse sein.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.ConfirmEmail)))
         .IsEqualTo("Bestaetigungs-E-Mail muss mit E-Mail-Adresse uebereinstimmen.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Slug)))
         .IsEqualTo("Bereichskuerzel muss mindestens 5 Zeichen enthalten.");
   }

   [Test]
   public async Task FormatsPolishFourFormCldrPluralsDeterministically()
   {
      await using var provider = BuildProvider();
      var validator = provider.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var model = CreateInvalidModel();

      using var result = validator.Validate(in model, new ValidationOptions { Language = "pl" });

      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Tag)))
         .IsEqualTo("Pole Etykieta musi miec co najmniej 1 znak.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.DisplayName)))
         .IsEqualTo("Pole Nazwa wyswietlana musi miec co najmniej 4 znaki.");
      await Assert.That(FindMessage(in result, nameof(LocalizedSignupModel.Slug)))
         .IsEqualTo("Pole Identyfikator musi miec co najmniej 5 znakow.");
   }

   [Test]
   public async Task UsesAmbientLocaleAndTenantScopeWhenLanguageIsUnsetAndRespectsExplicitOverride()
   {
      await using var provider = BuildProvider();
      var validator = provider.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var accessor = provider.GetRequiredService<ILocalizationContextAccessor>();
      var model = CreateInvalidModel();

      var tenantContext = new LocalizationContext(LocaleTag.Parse("de-DE"), scopeId: "tenant-enterprise");

      using (accessor.Push(tenantContext))
      {
         using (var ambientResult = validator.Validate(in model))
         {
            await Assert.That(FindMessage(in ambientResult, nameof(LocalizedSignupModel.Email)))
               .IsEqualTo("[Enterprise] Firmen-E-Mail-Adresse erforderlich.");
            await Assert.That(FindMessage(in ambientResult, nameof(LocalizedSignupModel.Tag)))
               .IsEqualTo("Schlagwort muss mindestens 1 Zeichen enthalten.");
         }

         using (var explicitResult = validator.Validate(in model, new ValidationOptions { Language = "en" }))
         {
            await Assert.That(FindMessage(in explicitResult, nameof(LocalizedSignupModel.Email)))
               .IsEqualTo("Email address must be a valid email address.");
         }
      }
   }

   [Test]
   public async Task AsyncValidationContextHonorsAmbientLocaleWhenLanguageIsUnset()
   {
      await using var provider = BuildProvider();
      var localizer = provider.GetRequiredService<IValidationLocalizer>();
      var accessor = provider.GetRequiredService<ILocalizationContextAccessor>();
      var opts = ValidationOptions.Default;

      using (accessor.Push(new LocalizationContext(LocaleTag.Parse("pl"))))
      {
         var asyncCtx = new AsyncValidationContext(in opts, localizer, provider);
         asyncCtx.AddError(
            nameof(LocalizedSignupModel.Email),
            ValidationErrorCodes.Email,
            "Fallback email error.");

         using var result = asyncCtx.Complete();
         await Assert.That(result.FirstError.Message)
            .IsEqualTo("Pole Adres e-mail musi byc poprawnym adresem e-mail.");
      }
   }

   [Test]
   public async Task PseudoLocaleFormatsSinglePassWithoutDoubleWrappingFieldNames()
   {
      await using var provider = BuildProvider();
      var validator = provider.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var model = CreateInvalidModel();

      using var result = validator.Validate(in model, new ValidationOptions { Language = "qps-ploc" });
      var emailMessage = FindMessage(in result, nameof(LocalizedSignupModel.Email));

      await Assert.That(emailMessage).StartsWith("[!! ");
      await Assert.That(emailMessage.Contains("[!! [!!", StringComparison.Ordinal)).IsFalse();
      await Assert.That(emailMessage.Contains("!!] !!]", StringComparison.Ordinal)).IsFalse();
   }

   [Test]
   public async Task MissingCatalogKeyDelegatesToFallbackLocalizerOrDefaultMessage()
   {
      await using var providerWithFallback = BuildProvider(fallback: new FallbackTestLocalizer());
      var validatorWithFallback = providerWithFallback.GetRequiredService<IValidator<LocalizedSignupModel>>();
      var model = CreateInvalidModel();

      using (var fallbackResult = validatorWithFallback.Validate(in model, new ValidationOptions { Language = "en" }))
      {
         await Assert.That(FindMessage(in fallbackResult, nameof(LocalizedSignupModel.UnmappedCode)))
            .IsEqualTo($"FALLBACK[en|{ValidationErrorCodes.Pattern}|UnmappedCode]");
      }

      await using var providerWithoutFallback = BuildProvider();
      var validatorWithoutFallback = providerWithoutFallback.GetRequiredService<IValidator<LocalizedSignupModel>>();

      using (var defaultResult = validatorWithoutFallback.Validate(in model, new ValidationOptions { Language = "en" }))
      {
         await Assert.That(FindMessage(in defaultResult, nameof(LocalizedSignupModel.UnmappedCode)))
            .Contains("UnmappedCode");
      }
   }

   [Test]
   public async Task SupportsKeyPrefixHtmlEscapingRawPropertyNamesDefaultScopeAndLongPrefix()
   {
      await using var provider = BuildProvider(opts =>
      {
         opts.KeyPrefix = "custom.";
         opts.LocalizePropertyNames = false;
         opts.EscapeMode = TextEscapeMode.Html;
         opts.UseAmbientContext = false;
         opts.ParseNumericArguments = false;
      });

      var localizer = provider.GetRequiredService<IValidationLocalizer>();
      var accessor = provider.GetRequiredService<ILocalizationContextAccessor>();

      using (accessor.Push(new LocalizationContext(LocaleTag.Parse("de"), scopeId: "tenant-enterprise")))
      {
         var htmlEscaped = localizer.Format(
            string.Empty,
            ValidationErrorCodes.Email,
            "default",
            new ValidationMessageArgs("<script>", "<script>"));

         await Assert.That(htmlEscaped).IsEqualTo("Custom prefixed email error for &lt;script&gt;.");
      }

      var formatter = provider.GetRequiredService<ILocalizationFormatter>();
      var defaultScopeLocalizer = new CatalogValidationLocalizer(
         formatter,
         accessor,
         new ValidationLocalizationOptions
         {
            DefaultScopeId = "tenant-enterprise",
            ParseNumericArguments = false
         });

      var scopedMessage = defaultScopeLocalizer.Format(
         "de",
         ValidationErrorCodes.Email,
         "default",
         new ValidationMessageArgs("Email", "Email"));

      await Assert.That(scopedMessage).IsEqualTo("[Enterprise] Firmen-E-Mail-Adresse erforderlich.");

      var longPrefixLocalizer = new CatalogValidationLocalizer(
         formatter,
         accessor,
         new ValidationLocalizationOptions { KeyPrefix = new string('p', 160) + "." });

      var longPrefixFallback = longPrefixLocalizer.Format(
         "en",
         ValidationErrorCodes.Email,
         "default-fallback",
         new ValidationMessageArgs("Email", "Email"));

      await Assert.That(longPrefixFallback).IsEqualTo("default-fallback");

      var emptyCodeFallback = defaultScopeLocalizer.Format(
         "en",
         string.Empty,
         "empty-code-default",
         new ValidationMessageArgs("Email", "Email"));

      await Assert.That(emptyCodeFallback).IsEqualTo("empty-code-default");
   }

   private static ServiceProvider BuildProvider(
      Action<ValidationLocalizationOptions>? configure = null,
      IValidationLocalizer? fallback = null)
   {
      var services = new ServiceCollection();

      services
         .AddBeskarLocalization(opts => opts.EnablePseudoLocalization = true)
         .AddCatalog(TestValidationCatalog.Instance)
         .UseInMemoryOverrides(overrides =>
         {
            overrides.TrySetOverride(
               "de",
               ValidationErrorCodes.Email,
               "[Enterprise] Firmen-{Property} erforderlich.",
               scopeId: "tenant-enterprise");
         });

      services
         .AddBeskarValidation()
         .UseBeskarLocalization(configure, fallback)
         .AddGeneratedValidators();

      return services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateOnBuild = true,
         ValidateScopes = true
      });
   }

   private static LocalizedSignupModel CreateInvalidModel()
      => new(
         Email: "not-an-email",
         ConfirmEmail: "different@beskar.dev",
         Tag: string.Empty,
         DisplayName: "Ab",
         Slug: "abc",
         Seats: 999,
         UnmappedCode: "invalid-123");

   private static string FindMessage(in PooledValidationResult result, string propertyPath)
   {
      for (var i = 0; i < result.Errors.Length; i++)
      {
         ref readonly var err = ref result.Errors[i];

         if (string.Equals(err.PropertyPath, propertyPath, StringComparison.Ordinal))
         {
            return err.Message;
         }
      }

      throw new InvalidOperationException($"No validation error found for '{propertyPath}'.");
   }
}
