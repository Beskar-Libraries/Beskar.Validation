using Beskar.Localization.Contracts.Attributes;

namespace Beskar.Validation.Example.Localization;

[LocalizationCatalog(
   BaseName = "ValidationMessages",
   DefaultLocale = "en",
   RequiredLocales = ["en", "de", "pl"],
   EmitPseudoLocale = true)]
public partial class ValidationMessages;
