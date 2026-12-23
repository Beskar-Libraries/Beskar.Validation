namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a birth date represents an age of at most <see cref="Years"/> full calendar years relative to <c>TimeProvider</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class MaxAgeAttribute(int years) : ValidationRuleAttribute
{
   /// <summary>Maximum permitted age in full calendar years.</summary>
   public int Years { get; } = years;
}
