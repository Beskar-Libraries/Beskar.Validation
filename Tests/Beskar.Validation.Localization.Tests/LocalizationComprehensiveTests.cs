using Beskar.Localization.Contracts.Interfaces;
using Beskar.Localization.DependencyInjection;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Localization.DependencyInjection;
using Beskar.Validation.Localization.Localizers;
using Beskar.Validation.Localization.Options;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Localization.Tests;

public sealed class LocalizationComprehensiveTests
{
   [Test]
   [Arguments("qps-ploc")]
   [Arguments("qps-plocm")]
   [Arguments("en-XA")]
   [Arguments("ar-XB")]
   public async Task PseudoLocalesNeverDoubleWrapLocalizedFieldNames(string pseudoLocale)
   {
      await using var provider = BuildProvider();
      var formatter = provider.GetRequiredService<ILocalizationFormatter>();
      var localizer = new CatalogValidationLocalizer(formatter);

      var msg = localizer.Format(
         pseudoLocale,
         ValidationErrorCodes.Email,
         "default",
         new ValidationMessageArgs("Email", "Email"));

      await Assert.That(msg).IsNotNull();
      await Assert.That(msg.Contains("[!! [!!", StringComparison.Ordinal)).IsFalse();
      await Assert.That(msg.Contains("!!] !!]", StringComparison.Ordinal)).IsFalse();
   }

   [Test]
   public async Task NullReturningFallbackFallsBackToDefaultMessageAndGuardsNullArgs()
   {
      await using var provider = BuildProvider();
      var formatter = provider.GetRequiredService<ILocalizationFormatter>();

      Assert.Throws<ArgumentNullException>(() => new CatalogValidationLocalizer(null!));

      BeskarValidationBuilder? nullBuilder = null;
      Assert.Throws<ArgumentNullException>(() => nullBuilder!.UseBeskarLocalization());

      var localizer = new CatalogValidationLocalizer(
         formatter,
         fallback: new NullReturningFallbackLocalizer());

      var unmapped = localizer.Format(
         "en",
         "validation.does_not_exist",
         "Safe default message.",
         new ValidationMessageArgs("Field", "Field"));

      await Assert.That(unmapped).IsEqualTo("Safe default message.");

      var whitespaceCode = localizer.Format(
         "en",
         "   ",
         "Whitespace code default.",
         new ValidationMessageArgs("Field", "Field"));

      await Assert.That(whitespaceCode).IsEqualTo("Whitespace code default.");
   }

   [Test]
   public async Task TrimmedLanguageEmptyFieldKeyPrefixAndNumericArgumentsWorkCleanly()
   {
      await using var provider = BuildProvider();
      var formatter = provider.GetRequiredService<ILocalizationFormatter>();

      var rawFieldLocalizer = new CatalogValidationLocalizer(
         formatter,
         options: new ValidationLocalizationOptions
         {
            FieldKeyPrefix = string.Empty,
            ParseNumericArguments = true
         });

      var trimmedLangMsg = rawFieldLocalizer.Format(
         "  de  ",
         ValidationErrorCodes.Email,
         "default",
         new ValidationMessageArgs("Email", "Email"));

      await Assert.That(trimmedLangMsg).IsEqualTo("Email muss eine gueltige E-Mail-Adresse sein.");

      var numericArgsMsg = rawFieldLocalizer.Format(
         "en",
         ValidationErrorCodes.Range,
         "default",
         new ValidationMessageArgs("Amount", "Amount", Min: "-10.5", Max: "99.75", Target: "Limit", Extra: "42"));

      await Assert.That(numericArgsMsg).Contains("-10.5");
      await Assert.That(numericArgsMsg).Contains("99.75");

      var defaultLocaleMsg = rawFieldLocalizer.Format(
         string.Empty,
         ValidationErrorCodes.Email,
         "default",
         new ValidationMessageArgs("Email", "Email"));

      await Assert.That(defaultLocaleMsg).IsEqualTo("Email must be a valid email address.");
   }

   private static ServiceProvider BuildProvider()
   {
      var services = new ServiceCollection();
      services
         .AddBeskarLocalization(opts => opts.EnablePseudoLocalization = true)
         .AddCatalog(TestValidationCatalog.Instance);

      return services.BuildServiceProvider();
   }
}
