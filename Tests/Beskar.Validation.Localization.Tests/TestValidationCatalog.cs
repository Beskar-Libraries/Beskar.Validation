using Beskar.Localization.Contracts.Attributes;

namespace Beskar.Validation.Localization.Tests;

[LocalizationCatalog(
   BaseName = "TestValidationCatalog",
   DefaultLocale = "en",
   RequiredLocales = ["en", "de", "pl"],
   EmitPseudoLocale = true)]
public partial class TestValidationCatalog;
