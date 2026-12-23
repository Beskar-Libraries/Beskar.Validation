namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Requires a string, collection, span/memory, GUID, <c>[TypeSafeId]</c>, or temporal value not to be empty.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NotEmptyAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, treats whitespace-only strings as non-empty.</summary>
   public bool AllowWhitespace { get; init; }
}
