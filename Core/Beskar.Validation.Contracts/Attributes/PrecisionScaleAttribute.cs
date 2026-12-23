namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a <see cref="decimal"/> value has at most <see cref="Precision"/> total significant digits and at most <see cref="Scale"/> digits after the decimal point.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class PrecisionScaleAttribute(int precision, int scale) : ValidationRuleAttribute
{
   /// <summary>Maximum total number of decimal digits.</summary>
   public int Precision { get; } = precision;

   /// <summary>Maximum number of digits to the right of the decimal point.</summary>
   public int Scale { get; } = scale;

   /// <summary>When <see langword="true"/>, trailing fractional zeros are normalized before counting digits and scale.</summary>
   public bool IgnoreTrailingZeros { get; init; }
}
