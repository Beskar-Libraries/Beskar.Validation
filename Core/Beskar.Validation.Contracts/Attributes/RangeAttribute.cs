using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric, temporal, or numeric <c>[TypeSafeId]</c> value falls within [<see cref="Min"/>, <see cref="Max"/>].
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class RangeAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer range rule.</summary>
   public RangeAttribute(long min, long max)
   {
      Min = min.ToString(CultureInfo.InvariantCulture);
      Max = max.ToString(CultureInfo.InvariantCulture);
   }

   /// <summary>Creates a floating-point range rule.</summary>
   public RangeAttribute(double min, double max)
   {
      Min = min.ToString("R", CultureInfo.InvariantCulture);
      Max = max.ToString("R", CultureInfo.InvariantCulture);
   }

   /// <summary>Creates an exact invariant-culture string-parsed range rule (ideal for <see cref="decimal"/>, <see cref="Int128"/>, <see cref="TimeSpan"/>, and <see cref="DateOnly"/>).</summary>
   public RangeAttribute(string min, string max)
   {
      Min = min;
      Max = max;
   }

   /// <summary>Invariant-culture representation of the lower bound.</summary>
   public string Min { get; }

   /// <summary>Invariant-culture representation of the upper bound.</summary>
   public string Max { get; }

   /// <summary>When <see langword="true"/>, the lower bound is strictly exclusive (<c>&gt; Min</c>).</summary>
   public bool ExclusiveMin { get; init; }

   /// <summary>When <see langword="true"/>, the upper bound is strictly exclusive (<c>&lt; Max</c>).</summary>
   public bool ExclusiveMax { get; init; }
}
