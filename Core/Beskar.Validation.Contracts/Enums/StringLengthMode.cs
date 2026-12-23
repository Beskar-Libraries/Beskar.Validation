using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Unit used when measuring string length constraints.
/// </summary>
[FastEnum]
public enum StringLengthMode : byte
{
   /// <summary>Counts UTF-16 <see cref="char"/> code units (<see cref="string.Length"/>).</summary>
   Utf16Chars = 0,

   /// <summary>Counts UTF-8 encoded byte length.</summary>
   Utf8Bytes = 1,

   /// <summary>Counts Unicode scalar values (<see cref="System.Text.Rune"/>).</summary>
   UnicodeRunes = 2
}
