namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Explicitly permits <see langword="null"/> on a <c>Patch&lt;T&gt;</c> or <c>Optional&lt;T&gt;</c> field even when nullable reference analysis treats the inner type as non-nullable.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class AllowExplicitNullAttribute : Attribute;
