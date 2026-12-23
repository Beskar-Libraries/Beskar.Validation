using Beskar.Localization.Contracts.Enums;

namespace Beskar.Validation.Localization.Options;

/// <summary>
/// Configuration controlling how <c>Beskar.Validation.Localization</c> maps validation error codes, field names, and ambient scopes onto <c>Beskar.Localization</c> catalogs.
/// </summary>
public sealed class ValidationLocalizationOptions
{
   /// <summary>Optional prefix prepended to validation error codes when looking up catalog keys (defaults to <see langword="null"/>, matching keys like <c>validation.email</c> directly).</summary>
   public string? KeyPrefix { get; set; }

   /// <summary>When <see langword="true"/> (default), translates <c>Property</c> and <c>Target</c> names using <see cref="FieldKeyPrefix"/> before substituting into templates, falling back to raw names when unmapped.</summary>
   public bool LocalizePropertyNames { get; set; } = true;

   /// <summary>Catalog key prefix used to look up localized property display names (defaults to <c>"validation.fields."</c>).</summary>
   public string FieldKeyPrefix { get; set; } = "validation.fields.";

   /// <summary>When <see langword="true"/> (default), reads <c>ILocalizationContextAccessor.Current</c> for ambient locale (when <c>ValidationOptions.Language</c> is unset) and per-tenant <c>ScopeId</c>.</summary>
   public bool UseAmbientContext { get; set; } = true;

   /// <summary>When <see langword="true"/> (default), parses numeric <c>Min</c>, <c>Max</c>, and <c>Extra</c> arguments into typed <see cref="long"/> or <see cref="decimal"/> <c>LocalizationArgument</c> values for ICU number and plural formatting.</summary>
   public bool ParseNumericArguments { get; set; } = true;

   /// <summary>Optional fallback tenant or scope identifier forwarded to <c>ILocalizationFormatter</c> when no ambient <c>ScopeId</c> is active.</summary>
   public string? DefaultScopeId { get; set; }

   /// <summary>Output escaping mode forwarded to <c>ILocalizationFormatter.TryWrite</c> (defaults to <see cref="TextEscapeMode.None"/>).</summary>
   public TextEscapeMode EscapeMode { get; set; } = TextEscapeMode.None;
}
