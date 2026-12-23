namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a signed numeric value is strictly less than zero.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NegativeAttribute : ValidationRuleAttribute;
