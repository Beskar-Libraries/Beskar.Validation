namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Excludes a member from automatic nested object validation.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class SkipValidationAttribute : Attribute;
