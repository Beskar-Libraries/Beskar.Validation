namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric value (or numeric <c>[TypeSafeId]</c>) is strictly greater than zero.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class PositiveAttribute : ValidationRuleAttribute;
