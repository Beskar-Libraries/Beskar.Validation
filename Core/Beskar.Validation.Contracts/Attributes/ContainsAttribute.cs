namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string contains <see cref="Value"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class ContainsAttribute(string value) : ValidationRuleAttribute
{
   /// <summary>Required substring.</summary>
   public string Value { get; } = value;

   /// <summary>String comparison mode (defaults to <see cref="StringComparison.Ordinal"/>).</summary>
   public StringComparison Comparison { get; init; } = StringComparison.Ordinal;
}
