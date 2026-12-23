namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a value does not match any of the compile-time <see cref="Values"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class DisallowedValuesAttribute(params object[] values) : ValidationRuleAttribute
{
   /// <summary>Forbidden compile-time constant values.</summary>
   public object[] Values { get; } = values;

   /// <summary>When <see langword="true"/>, compares string values using <see cref="StringComparison.OrdinalIgnoreCase"/>.</summary>
   public bool IgnoreCase { get; init; }
}
