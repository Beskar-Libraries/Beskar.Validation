namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string has no leading or trailing whitespace.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class TrimmedAttribute : ValidationRuleAttribute;
