using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric, temporal, or numeric <c>[TypeSafeId]</c> value is strictly less than <see cref="Value"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class LessThanAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer threshold.</summary>
   public LessThanAttribute(long value)
      => Value = value.ToString(CultureInfo.InvariantCulture);

   /// <summary>Creates a floating-point threshold.</summary>
   public LessThanAttribute(double value)
      => Value = value.ToString("R", CultureInfo.InvariantCulture);

   /// <summary>Creates an exact invariant-culture string-parsed threshold.</summary>
   public LessThanAttribute(string value)
      => Value = value;

   /// <summary>Invariant-culture threshold value.</summary>
   public string Value { get; }
}
