namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a recognized ISO 4217 3-letter currency code (for example, <c>"USD"</c>, <c>"EUR"</c>, <c>"GBP"</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class IsoCurrencyCodeAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, accepts lowercase letters; defaults to <see langword="false"/> (strict uppercase).</summary>
   public bool IgnoreCase { get; init; }
}
