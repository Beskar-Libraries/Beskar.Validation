namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string contains only ASCII letters and digits, or Unicode letters/digits when <see cref="AllowUnicode"/> is enabled.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class AlphaNumericAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, allows Unicode letters and digits via <see cref="char.IsLetterOrDigit(char)"/>.</summary>
   public bool AllowUnicode { get; init; }
}
