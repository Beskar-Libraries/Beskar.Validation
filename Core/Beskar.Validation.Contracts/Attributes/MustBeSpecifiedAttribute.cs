namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Requires a <c>Patch&lt;T&gt;</c> or <c>Optional&lt;T&gt;</c> property to be explicitly specified (not omitted), while still permitting explicit <see langword="null"/> if allowed by nullability.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class MustBeSpecifiedAttribute : ValidationRuleAttribute;
