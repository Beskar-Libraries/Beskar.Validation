using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every numeric or numeric <c>[TypeSafeId]</c> element in a collection falls within [<see cref="Min"/>, <see cref="Max"/>].
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class ItemRangeAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer item range rule.</summary>
   public ItemRangeAttribute(long min, long max)
   {
      Min = min.ToString(CultureInfo.InvariantCulture);
      Max = max.ToString(CultureInfo.InvariantCulture);
   }

   /// <summary>Creates a floating-point item range rule.</summary>
   public ItemRangeAttribute(double min, double max)
   {
      Min = min.ToString("R", CultureInfo.InvariantCulture);
      Max = max.ToString("R", CultureInfo.InvariantCulture);
   }

   /// <summary>Creates an invariant-culture string-parsed item range rule.</summary>
   public ItemRangeAttribute(string min, string max)
   {
      Min = min;
      Max = max;
   }

   /// <summary>Invariant-culture lower bound.</summary>
   public string Min { get; }

   /// <summary>Invariant-culture upper bound.</summary>
   public string Max { get; }
}
