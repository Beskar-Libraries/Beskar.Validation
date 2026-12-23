using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class NumericBoundsComprehensiveModel
{
   [Min(10)]
   [Max(100)]
   public int IntMinMax { get; init; } = 50;

   [Range(1, 10, ExclusiveMin = true, ExclusiveMax = true)]
   public int ExclusiveIntRange { get; init; } = 5;

   [GreaterThan(0)]
   [LessThan(1000)]
   public long LongOpenBounds { get; init; } = 500;

   [Positive]
   public int PositiveVal { get; init; } = 1;

   [Negative]
   public int NegativeVal { get; init; } = -1;

   [NonNegative]
   public int NonNegativeVal { get; init; }

   [NonPositive]
   public int NonPositiveVal { get; init; }

   [Finite]
   [Range(0.0, 1.0)]
   public double BoundedDouble { get; init; } = 0.5;

   [Finite]
   public float FiniteFloat { get; init; } = 1.5f;

   [MultipleOf(0.25)]
   public decimal QuarterStepDecimal { get; init; } = 1.50m;

   [MultipleOf(5)]
   public long MultipleOfFiveLong { get; init; } = 25;

   [PrecisionScale(6, 2, IgnoreTrailingZeros = false)]
   public decimal StrictScaleDecimal { get; init; } = 1234.56m;

   [PrecisionScale(6, 2, IgnoreTrailingZeros = true)]
   public decimal RelaxedScaleDecimal { get; init; } = 1234.5000m;
}
