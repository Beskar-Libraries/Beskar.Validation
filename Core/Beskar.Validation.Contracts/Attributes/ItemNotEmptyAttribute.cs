namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that no element in a collection is null, empty, or whitespace.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ItemNotEmptyAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, treats whitespace-only string items as non-empty.</summary>
   public bool AllowWhitespace { get; init; }
}
