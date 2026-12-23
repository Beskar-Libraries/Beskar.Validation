namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string conforms to Semantic Versioning 2.0.0 (<c>MAJOR.MINOR.PATCH[-prerelease][+build]</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class SemVerAttribute : ValidationRuleAttribute;
