using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric, temporal, or numeric <c>[TypeSafeId]</c> value is strictly greater than <see cref="Value"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class GreaterThanAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer threshold.</summary>
   public GreaterThanAttribute(long value)
      => Value = value.ToString(CultureInfo.InvariantCulture);

   /// <summary>Creates a floating-point threshold.</summary>
   public GreaterThanAttribute(double value)
      => Value = value.ToString("R", CultureInfo.InvariantCulture);

   /// <summary>Creates an exact invariant-culture string-parsed threshold.</summary>
   public GreaterThanAttribute(string value)
      => Value = value;

   /// <summary>Invariant-culture threshold value.</summary>
   public string Value { get; }
}
