namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every enum element in a collection is a defined member.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ItemDefinedEnumAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, rejects zero/default enum elements.</summary>
   public bool DisallowZero { get; init; }
}
