namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Requires a reference, nullable value type, or specified <c>Patch&lt;T&gt;</c>/<c>Optional&lt;T&gt;</c> not to be <see langword="null"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NotNullAttribute : ValidationRuleAttribute;
