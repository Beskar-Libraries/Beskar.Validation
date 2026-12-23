using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric, temporal, or numeric <c>[TypeSafeId]</c> value does not exceed <see cref="Value"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class MaxAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer maximum bound.</summary>
   public MaxAttribute(long value)
      => Value = value.ToString(CultureInfo.InvariantCulture);

   /// <summary>Creates a floating-point maximum bound.</summary>
   public MaxAttribute(double value)
      => Value = value.ToString("R", CultureInfo.InvariantCulture);

   /// <summary>Creates an exact invariant-culture string-parsed maximum bound.</summary>
   public MaxAttribute(string value)
      => Value = value;

   /// <summary>Invariant-culture maximum bound value.</summary>
   public string Value { get; }

   /// <summary>When <see langword="true"/>, enforces strictly less than (<c>&lt;</c>) instead of <c>&lt;=</c>.</summary>
   public bool Exclusive { get; init; }
}
