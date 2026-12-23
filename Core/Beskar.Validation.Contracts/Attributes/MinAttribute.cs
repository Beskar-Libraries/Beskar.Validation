using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric, temporal, or numeric <c>[TypeSafeId]</c> value is at least <see cref="Value"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class MinAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer minimum bound.</summary>
   public MinAttribute(long value)
      => Value = value.ToString(CultureInfo.InvariantCulture);

   /// <summary>Creates a floating-point minimum bound.</summary>
   public MinAttribute(double value)
      => Value = value.ToString("R", CultureInfo.InvariantCulture);

   /// <summary>Creates an exact invariant-culture string-parsed minimum bound.</summary>
   public MinAttribute(string value)
      => Value = value;

   /// <summary>Invariant-culture minimum bound value.</summary>
   public string Value { get; }

   /// <summary>When <see langword="true"/>, enforces strictly greater than (<c>&gt;</c>) instead of <c>&gt;=</c>.</summary>
   public bool Exclusive { get; init; }
}
