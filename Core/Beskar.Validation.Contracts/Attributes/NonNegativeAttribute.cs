namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric value (or numeric <c>[TypeSafeId]</c>) is greater than or equal to zero.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NonNegativeAttribute : ValidationRuleAttribute;
