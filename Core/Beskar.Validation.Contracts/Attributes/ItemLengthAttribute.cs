using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every string element in a collection satisfies length bounds [<see cref="Min"/>, <see cref="Max"/>].
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class ItemLengthAttribute(int min, int max) : ValidationRuleAttribute
{
   /// <summary>Inclusive minimum item length.</summary>
   public int Min { get; } = min;

   /// <summary>Inclusive maximum item length.</summary>
   public int Max { get; } = max;

   /// <summary>Measurement unit for string items.</summary>
   public StringLengthMode Mode { get; init; } = StringLengthMode.Utf16Chars;
}
