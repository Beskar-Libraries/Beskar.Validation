namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string contains only ASCII letters (<c>A-Z</c>, <c>a-z</c>), or Unicode letters when <see cref="AllowUnicode"/> is enabled.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class AlphaAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, allows Unicode letters via <see cref="char.IsLetter(char)"/>.</summary>
   public bool AllowUnicode { get; init; }
}
