namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string ends with <see cref="Suffix"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class EndsWithAttribute(string suffix) : ValidationRuleAttribute
{
   /// <summary>Required trailing suffix.</summary>
   public string Suffix { get; } = suffix;

   /// <summary>String comparison mode (defaults to <see cref="StringComparison.Ordinal"/>).</summary>
   public StringComparison Comparison { get; init; } = StringComparison.Ordinal;
}
