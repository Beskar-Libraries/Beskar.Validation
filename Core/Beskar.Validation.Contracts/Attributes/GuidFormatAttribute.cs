namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string parses as a <see cref="Guid"/> (or inspects a <see cref="Guid"/> or <see cref="Guid"/>-backed <c>[TypeSafeId]</c>) with optional non-empty and UUID version checks.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class GuidFormatAttribute : ValidationRuleAttribute
{
   /// <summary>Optional exact UUID version required (1 through 8); 0 disables version checking.</summary>
   public int Version { get; init; }

   /// <summary>When <see langword="true"/>, rejects <see cref="Guid.Empty"/> (all zeros).</summary>
   public bool DisallowEmpty { get; init; } = true;
}
