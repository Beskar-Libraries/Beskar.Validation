# Beskar.Localization Adapter (`Beskar.Validation.Localization`)

`Beskar.Validation.Localization` bridges `Beskar.Validation`'s `IValidationLocalizer` directly onto `Beskar.Localization`'s compiled JSON / GNU Gettext PO catalogs, CLDR TR35 plural rules, ICU MessageFormat, localized field display names, ambient locale scopes, synthetic pseudo-locales, and per-tenant runtime overrides.

## Setup

### 1. Define a Compile-Time `Beskar.Localization` Catalog

Add locale files as `<AdditionalFiles Include="Locales\**\*.json" />` using `ValidationErrorCodes` dotted keys and optional `validation.fields.*` display names:

`Locales/ValidationMessages.en.json`:

```json
{
  "validation": {
    "email": "{Property} must be a valid email address.",
    "min_length": "{Property} must have at least {Min, plural, one{# character} other{# characters}}.",
    "range": "{Property} must be between {Min} and {Max}.",
    "fields": {
      "Email": "Email address",
      "DisplayName": "Display name"
    }
  }
}
```

Declare the partial catalog:

```csharp
using Beskar.Localization.Contracts.Attributes;

[LocalizationCatalog(
   BaseName = "ValidationMessages",
   DefaultLocale = "en",
   RequiredLocales = ["en", "de", "pl"],
   EmitPseudoLocale = true)]
public partial class ValidationMessages;
```

### 2. Wire DI

```csharp
builder.Services
   .AddBeskarLocalization(opts => opts.EnablePseudoLocalization = true)
   .AddCatalog(ValidationMessages.Instance)
   .UseInMemoryOverrides(overrides =>
   {
      overrides.TrySetOverride("de", ValidationErrorCodes.Email, "[Enterprise] Bitte Firmen-{Property} angeben.", scopeId: "tenant-enterprise");
   });

builder.Services
   .AddBeskarValidation()
   .UseBeskarLocalization(opts =>
   {
      opts.LocalizePropertyNames = true;
      opts.FieldKeyPrefix = "validation.fields.";
   })
   .AddGeneratedValidators();
```

Once registered, `CatalogValidationLocalizer` is resolved automatically by `IValidator<T>`, `IAsyncValidator<T>`, `IOptions<T>.ValidateBeskar()`, `Beskar.Validation.Pipelines`, and `Beskar.Validation.AspNetCore`.

---

## How Arguments & Ambient Context Work

- **Stack-allocated argument passing**: `CatalogValidationLocalizer` packs up to 6 `LocalizationArgument` entries (`Property`, `Path`, `Min`, `Max`, `Target`, `Extra`) inside a `[InlineArray(6)]` stack buffer and formats into a pooled `IBufferWriter<char>` via `ILocalizationFormatter.TryWrite(...)`.
- **Typed numeric bounds**: When `ParseNumericArguments = true` (default), numeric `Min`, `Max`, and `Extra` bounds are passed as typed `Int64` / `Decimal` arguments so CLDR plurals (including Polish 4-form and Arabic 6-form rules) and ICU `{Min, number}` work natively.
- **Localized field names**: When `LocalizePropertyNames = true` (default), `Property` and `Target` are first looked up under `{FieldKeyPrefix}{Name}` (default `"validation.fields."`), falling back cleanly to the raw property name if unmapped.
- **Ambient locale & tenant `ScopeId`**: When `ValidationOptions.Language` is unset and `ILocalizationContextAccessor.Current` is active (for example via `Beskar.Localization.AspNetCore`'s `app.UseBeskarLocalization()` middleware or `accessor.Push(...)`), the active ambient locale and `ScopeId` are applied automatically. An explicit `ValidationOptions.Language` always takes precedence over the ambient locale.
- **Clean fallback**: Any validation code not present in registered catalogs falls back to the optional `fallback` `IValidationLocalizer` or the rule's built-in English `defaultMessage`.

---

## `ValidationLocalizationOptions`

| Option | Default | Description |
| :--- | :--- | :--- |
| `KeyPrefix` | `null` | Optional prefix prepended to validation codes before catalog lookup (e.g. `"errors."` -> `"errors.validation.email"`). |
| `LocalizePropertyNames` | `true` | Translates `Property` and `Target` names via `FieldKeyPrefix` before template substitution. |
| `FieldKeyPrefix` | `"validation.fields."` | Key prefix used for field display-name lookups. |
| `UseAmbientContext` | `true` | Reads `ILocalizationContextAccessor.Current` for ambient locale (when `ValidationOptions.Language` is unset) and per-tenant `ScopeId`. |
| `ParseNumericArguments` | `true` | Parses numeric `Min`, `Max`, and `Extra` strings into typed `Int64` / `Decimal` `LocalizationArgument` values. |
| `DefaultScopeId` | `null` | Fallback runtime override scope identifier when no ambient `ScopeId` is active. |
| `EscapeMode` | `TextEscapeMode.None` | Output escaping forwarded to `ILocalizationFormatter.TryWrite(...)`. |
