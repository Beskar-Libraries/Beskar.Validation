namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that no element in a collection is <see langword="null"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ItemNotNullAttribute : ValidationRuleAttribute;
