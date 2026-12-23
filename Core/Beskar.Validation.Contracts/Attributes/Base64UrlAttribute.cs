namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is valid RFC 4648 URL-safe Base64 (<c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, <c>-</c>, <c>_</c>, optional padding).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class Base64UrlAttribute : ValidationRuleAttribute;
