namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string contains no whitespace characters.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NoWhitespaceAttribute : ValidationRuleAttribute;
