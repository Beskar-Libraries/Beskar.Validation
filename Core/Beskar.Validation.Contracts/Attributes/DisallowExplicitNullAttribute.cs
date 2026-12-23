namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Forbids an explicit <see langword="null"/> on a <c>Patch&lt;T&gt;</c> or <c>Optional&lt;T&gt;</c> field while still allowing the field to be omitted.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class DisallowExplicitNullAttribute : ValidationRuleAttribute;
