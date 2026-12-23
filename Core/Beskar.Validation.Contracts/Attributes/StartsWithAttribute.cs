namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string starts with <see cref="Prefix"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class StartsWithAttribute(string prefix) : ValidationRuleAttribute
{
   /// <summary>Required leading prefix.</summary>
   public string Prefix { get; } = prefix;

   /// <summary>String comparison mode (defaults to <see cref="StringComparison.Ordinal"/>).</summary>
   public StringComparison Comparison { get; init; } = StringComparison.Ordinal;
}
