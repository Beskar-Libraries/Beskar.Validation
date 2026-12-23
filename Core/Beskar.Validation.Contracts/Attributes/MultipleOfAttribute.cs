using System.Globalization;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a numeric value is an exact multiple of <see cref="Step"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class MultipleOfAttribute : ValidationRuleAttribute
{
   /// <summary>Creates an integer step rule.</summary>
   public MultipleOfAttribute(long step)
      => Step = step.ToString(CultureInfo.InvariantCulture);

   /// <summary>Creates a floating-point step rule.</summary>
   public MultipleOfAttribute(double step)
      => Step = step.ToString("R", CultureInfo.InvariantCulture);

   /// <summary>Creates an exact invariant-culture string-parsed step rule (ideal for <see cref="decimal"/>).</summary>
   public MultipleOfAttribute(string step)
      => Step = step;

   /// <summary>Invariant-culture step divisor.</summary>
   public string Step { get; }
}
