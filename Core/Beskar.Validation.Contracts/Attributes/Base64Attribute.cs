namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is valid RFC 4648 standard Base64 without allocating decoded byte arrays.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class Base64Attribute : ValidationRuleAttribute;
