namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a recognized ISO 3166-1 alpha-2 country code (for example, <c>"US"</c>, <c>"DE"</c>, <c>"JP"</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class IsoCountryCodeAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, accepts lowercase letters; defaults to <see langword="false"/> (strict uppercase).</summary>
   public bool IgnoreCase { get; init; }
}
