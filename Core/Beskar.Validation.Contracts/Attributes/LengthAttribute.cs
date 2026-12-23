using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string or collection length is within the inclusive range [<see cref="Min"/>, <see cref="Max"/>].
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class LengthAttribute(int min, int max) : ValidationRuleAttribute
{
   /// <summary>Inclusive minimum length.</summary>
   public int Min { get; } = min;

   /// <summary>Inclusive maximum length.</summary>
   public int Max { get; } = max;

   /// <summary>Measurement unit for strings (UTF-16 chars, UTF-8 bytes, or Unicode runes).</summary>
   public StringLengthMode Mode { get; init; } = StringLengthMode.Utf16Chars;
}
