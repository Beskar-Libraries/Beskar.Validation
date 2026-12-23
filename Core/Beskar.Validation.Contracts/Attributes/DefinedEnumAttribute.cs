namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that an enum value is a defined member (using <c>IsFastDefined()</c> automatically for <c>[FastEnum]</c> types, or a generated O(1) switch / flags bitmask).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class DefinedEnumAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, rejects the zero/default enum value even if defined (useful for <c>Unknown = 0</c> sentinels).</summary>
   public bool DisallowZero { get; init; }
}
