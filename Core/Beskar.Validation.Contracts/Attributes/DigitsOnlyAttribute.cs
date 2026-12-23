namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every character in a string is an ASCII decimal digit (<c>'0'</c>-<c>'9'</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class DigitsOnlyAttribute : ValidationRuleAttribute;
