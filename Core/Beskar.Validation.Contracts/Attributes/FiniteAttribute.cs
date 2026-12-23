namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a floating-point value (<see cref="float"/>, <see cref="double"/>, or <see cref="Half"/>) is neither <c>NaN</c> nor infinite.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class FiniteAttribute : ValidationRuleAttribute;
