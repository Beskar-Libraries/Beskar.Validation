namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Explicitly validates a nested <c>IBeskarValidatable</c> object property and pushes its name onto the validation path.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ValidateNestedAttribute : ValidationRuleAttribute;
