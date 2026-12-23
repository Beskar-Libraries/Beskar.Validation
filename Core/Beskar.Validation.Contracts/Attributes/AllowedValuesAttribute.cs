namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a value equals one of the compile-time <see cref="Values"/> (emitted as an O(1) switch expression).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class AllowedValuesAttribute(params object[] values) : ValidationRuleAttribute
{
   /// <summary>Permitted compile-time constant values.</summary>
   public object[] Values { get; } = values;

   /// <summary>When <see langword="true"/>, compares string values using <see cref="StringComparison.OrdinalIgnoreCase"/>.</summary>
   public bool IgnoreCase { get; init; }
}
