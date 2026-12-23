namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a syntactically valid email address using a zero-allocation linear-time span parser.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class EmailAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, requires a dot in the domain part (defaults to <see langword="true"/>).</summary>
   public bool RequireTopLevelDomain { get; init; } = true;
}
