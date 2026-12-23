namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every string element in a collection is a valid email address.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ItemEmailAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/> (default), requires a dot in each email domain.</summary>
   public bool RequireTopLevelDomain { get; init; } = true;
}
