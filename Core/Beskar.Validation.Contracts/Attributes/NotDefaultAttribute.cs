namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Rejects the uninitialized <see langword="default"/> value for a value type, enum, GUID, or <c>[TypeSafeId]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NotDefaultAttribute : ValidationRuleAttribute;
