namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every <c>[TypeSafeId]</c> element in a collection is non-empty (with optional positivity and UUID version checks).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ItemValidTypeSafeIdAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, requires signed numeric identifiers to have <c>Value &gt; 0</c>.</summary>
   public bool RequirePositive { get; init; }

   /// <summary>Optional exact UUID version required (1 through 8) when underlying type is <see cref="Guid"/>.</summary>
   public int GuidVersion { get; init; }
}
