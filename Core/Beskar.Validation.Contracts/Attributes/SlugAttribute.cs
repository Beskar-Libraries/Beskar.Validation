namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a lowercase URL-safe slug (<c>[a-z0-9]+(?:-[a-z0-9]+)*</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class SlugAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, permits underscores (<c>_</c>) in addition to hyphens (<c>-</c>).</summary>
   public bool AllowUnderscore { get; init; }
}
