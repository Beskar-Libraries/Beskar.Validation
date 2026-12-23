namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates a <c>Beskar.Memory</c> <c>[TypeSafeId]</c> (<c>ITypeSafeIdentifier&lt;TUnderlying&gt;</c>) is non-empty, with optional positivity and UUID version checks.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ValidTypeSafeIdAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, requires signed numeric identifiers to have <c>Value &gt; 0</c> rather than merely non-zero.</summary>
   public bool RequirePositive { get; init; }

   /// <summary>Optional exact UUID version required (1 through 8) when the underlying type is <see cref="Guid"/>.</summary>
   public int GuidVersion { get; init; }
}
