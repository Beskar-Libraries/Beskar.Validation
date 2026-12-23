using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string or collection has at least <see cref="Length"/> items or characters.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class MinLengthAttribute(int length) : ValidationRuleAttribute
{
   /// <summary>Inclusive minimum length.</summary>
   public int Length { get; } = length;

   /// <summary>Measurement unit for strings (UTF-16 chars, UTF-8 bytes, or Unicode runes).</summary>
   public StringLengthMode Mode { get; init; } = StringLengthMode.Utf16Chars;
}
