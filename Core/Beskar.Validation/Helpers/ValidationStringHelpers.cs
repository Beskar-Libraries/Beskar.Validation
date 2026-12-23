using System.Buffers;
using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Memory.Owners;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Helpers;

/// <summary>
/// Zero-allocation, linear-time span helpers for string, character-class, encoding, and <see cref="ISpanParsable{TSelf}"/> validation.
/// </summary>
public static class ValidationStringHelpers
{
   private static readonly FrozenSet<string> KnownIsoCountryCodes = BuildKnownCountryCodes();
   private static readonly FrozenSet<string> KnownIsoCurrencyCodes = BuildKnownCurrencyCodes();

   /// <summary>Measures the length of <paramref name="value"/> in UTF-16 code units, UTF-8 bytes, or Unicode scalar runes.</summary>
   public static int MeasureLength(ReadOnlySpan<char> value, StringLengthMode mode)
   {
      return mode switch
      {
         StringLengthMode.Utf16Chars => value.Length,
         StringLengthMode.Utf8Bytes => Encoding.UTF8.GetByteCount(value),
         StringLengthMode.UnicodeRunes => CountRunes(value),
         _ => value.Length
      };
   }

   /// <summary>Parses <paramref name="value"/> via a constrained generic call so explicit <see cref="ISpanParsable{TSelf}"/> implementations compile cleanly.</summary>
   public static bool TrySpanParse<T>(ReadOnlySpan<char> value)
      where T : ISpanParsable<T>
      => T.TryParse(value, CultureInfo.InvariantCulture, out _);

   /// <summary>Validates that every character is 7-bit ASCII (or printable 0x20-0x7E when <paramref name="printableOnly"/> is set).</summary>
   public static bool IsAscii(ReadOnlySpan<char> value, bool printableOnly)
   {
      if (printableOnly)
      {
         for (var i = 0; i < value.Length; i++)
         {
            var c = value[i];

            if (c < 0x20 || c > 0x7E)
            {
               return false;
            }
         }

         return true;
      }

      return Ascii.IsValid(value);
   }

   /// <summary>Validates that every character is an alphabetic letter.</summary>
   public static bool IsAlpha(ReadOnlySpan<char> value, bool allowUnicode)
   {
      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (allowUnicode)
         {
            if (!char.IsLetter(c))
            {
               return false;
            }
         }
         else if (!char.IsAsciiLetter(c))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates that every character is a letter or decimal digit.</summary>
   public static bool IsAlphaNumeric(ReadOnlySpan<char> value, bool allowUnicode)
   {
      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (allowUnicode)
         {
            if (!char.IsLetterOrDigit(c))
            {
               return false;
            }
         }
         else if (!char.IsAsciiLetterOrDigit(c))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates that every character is an ASCII decimal digit.</summary>
   public static bool IsDigitsOnly(ReadOnlySpan<char> value)
   {
      for (var i = 0; i < value.Length; i++)
      {
         if (!char.IsAsciiDigit(value[i]))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates that <paramref name="value"/> contains no whitespace characters.</summary>
   public static bool HasNoWhitespace(ReadOnlySpan<char> value)
   {
      for (var i = 0; i < value.Length; i++)
      {
         if (char.IsWhiteSpace(value[i]))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates that <paramref name="value"/> contains no forbidden control characters.</summary>
   public static bool HasNoControlChars(ReadOnlySpan<char> value, bool allowTab, bool allowNewLines)
   {
      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (c == '\t' && allowTab)
         {
            continue;
         }

         if ((c == '\r' || c == '\n') && allowNewLines)
         {
            continue;
         }

         if (char.IsControl(c) || (!allowNewLines && (c == '\u2028' || c == '\u2029')))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates that <paramref name="value"/> has neither leading nor trailing whitespace.</summary>
   public static bool IsTrimmed(ReadOnlySpan<char> value)
      => value.Length == 0 || (!char.IsWhiteSpace(value[0]) && !char.IsWhiteSpace(value[^1]));

   /// <summary>Validates a string GUID and optional non-empty and UUID version requirements.</summary>
   public static bool IsValidGuid(ReadOnlySpan<char> value, int requiredVersion, bool disallowEmpty)
   {
      if (value.Length == 0 || char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]) || !Guid.TryParse(value, out var parsed))
      {
         return false;
      }

      return IsValidGuidValue(parsed, requiredVersion, disallowEmpty);
   }

   /// <summary>Validates a <see cref="Guid"/> value against optional non-empty and UUID version requirements.</summary>
   public static bool IsValidGuidValue(Guid value, int requiredVersion, bool disallowEmpty)
   {
      if (disallowEmpty && value == Guid.Empty)
      {
         return false;
      }

      if (requiredVersion is >= 1 and <= 8 && value.Version != requiredVersion)
      {
         return false;
      }

      return true;
   }

   /// <summary>Validates RFC 4648 standard Base64 without allocating decoded byte buffers.</summary>
   public static bool IsValidBase64(ReadOnlySpan<char> value)
   {
      if (value.Length == 0 || (value.Length & 3) != 0)
      {
         return false;
      }

      var padding = 0;

      if (value[^1] == '=')
      {
         padding++;

         if (value[^2] == '=')
         {
            padding++;
         }
      }

      var dataEnd = value.Length - padding;

      for (var i = 0; i < dataEnd; i++)
      {
         var c = value[i];

         if (!char.IsAsciiLetterOrDigit(c) && c != '+' && c != '/')
         {
            return false;
         }
      }

      if (padding == 1)
      {
         var lastBits = Base64CharValue(value[dataEnd - 1]);

         if ((lastBits & 0x03) != 0)
         {
            return false;
         }
      }
      else if (padding == 2)
      {
         var lastBits = Base64CharValue(value[dataEnd - 1]);

         if ((lastBits & 0x0F) != 0)
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates RFC 4648 URL-safe Base64 without allocating.</summary>
   public static bool IsValidBase64Url(ReadOnlySpan<char> value)
   {
      if (value.Length == 0)
      {
         return false;
      }

      var len = value.Length;
      var padding = 0;

      while (len > 0 && value[len - 1] == '=')
      {
         padding++;
         len--;
      }

      if (padding > 2 || len == 0)
      {
         return false;
      }

      if (padding > 0 && (value.Length & 3) != 0)
      {
         return false;
      }

      var remainder = len & 3;

      if (remainder == 1)
      {
         return false;
      }

      for (var i = 0; i < len; i++)
      {
         var c = value[i];

         if (!char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_')
         {
            return false;
         }
      }

      if (remainder == 2)
      {
         var lastBits = Base64UrlCharValue(value[len - 1]);

         if ((lastBits & 0x0F) != 0)
         {
            return false;
         }
      }
      else if (remainder == 3)
      {
         var lastBits = Base64UrlCharValue(value[len - 1]);

         if ((lastBits & 0x03) != 0)
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates hexadecimal strings with optional <c>0x</c> prefix and even-length enforcement.</summary>
   public static bool IsValidHex(ReadOnlySpan<char> value, bool requireEvenLength, bool allowPrefix)
   {
      if (allowPrefix && value.Length >= 2 && value[0] == '0' && (value[1] == 'x' || value[1] == 'X'))
      {
         value = value[2..];
      }

      if (value.Length == 0 || (requireEvenLength && (value.Length & 1) != 0))
      {
         return false;
      }

      for (var i = 0; i < value.Length; i++)
      {
         if (!char.IsAsciiHexDigit(value[i]))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates well-formed JSON using a zero-reflection <see cref="Utf8JsonReader"/> pass.</summary>
   public static bool IsValidJson(ReadOnlySpan<char> value, bool requireObject, int maxDepth)
   {
      if (value.Length == 0)
      {
         return false;
      }

      var effectiveDepth = maxDepth > 0 ? maxDepth : 32;
      var byteCount = Encoding.UTF8.GetByteCount(value);
      Span<byte> stackBytes = stackalloc byte[512];
      SpanOwner<byte> rented = default;

      try
      {
         var dest = byteCount <= stackBytes.Length
            ? stackBytes
            : (rented = SpanOwner<byte>.Allocate(byteCount)).Span;

         var written = Encoding.UTF8.GetBytes(value, dest);
         var reader = new Utf8JsonReader(dest[..written], new JsonReaderOptions
         {
            MaxDepth = effectiveDepth,
            CommentHandling = JsonCommentHandling.Disallow,
            AllowTrailingCommas = false
         });

         try
         {
            if (!reader.Read())
            {
               return false;
            }

            if (requireObject && reader.TokenType != JsonTokenType.StartObject)
            {
               return false;
            }

            reader.Skip();
            return !reader.Read() && reader.BytesConsumed == written;
         }
         catch (JsonException)
         {
            return false;
         }
      }
      finally
      {
         rented.Dispose();
      }
   }

   /// <summary>Validates a lowercase URL-safe slug.</summary>
   public static bool IsValidSlug(ReadOnlySpan<char> value, bool allowUnderscore)
   {
      if (value.Length == 0)
      {
         return false;
      }

      var prevSeparator = true;

      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];
         var isSeparator = c == '-' || (allowUnderscore && c == '_');

         if (isSeparator)
         {
            if (prevSeparator || i == value.Length - 1)
            {
               return false;
            }

            prevSeparator = true;
         }
         else if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
         {
            prevSeparator = false;
         }
         else
         {
            return false;
         }
      }

      return !prevSeparator;
   }

   /// <summary>Validates Semantic Versioning 2.0.0 (<c>MAJOR.MINOR.PATCH[-prerelease][+build]</c>).</summary>
   public static bool IsValidSemVer(ReadOnlySpan<char> value)
   {
      if (value.Length < 5)
      {
         return false;
      }

      var pos = 0;

      if (!TryReadSemVerNumeric(value, ref pos) || pos >= value.Length || value[pos++] != '.')
      {
         return false;
      }

      if (!TryReadSemVerNumeric(value, ref pos) || pos >= value.Length || value[pos++] != '.')
      {
         return false;
      }

      if (!TryReadSemVerNumeric(value, ref pos))
      {
         return false;
      }

      if (pos == value.Length)
      {
         return true;
      }

      if (value[pos] == '-')
      {
         pos++;

         if (!TryReadSemVerIdentifiers(value, ref pos, rejectLeadingZeroNumeric: true, stopAtPlus: true))
         {
            return false;
         }
      }

      if (pos < value.Length)
      {
         if (value[pos] != '+')
         {
            return false;
         }

         pos++;

         if (!TryReadSemVerIdentifiers(value, ref pos, rejectLeadingZeroNumeric: false, stopAtPlus: false))
         {
            return false;
         }
      }

      return pos == value.Length;
   }

   /// <summary>Validates ISO 3166-1 alpha-2 two-letter country code against assigned regional codes.</summary>
   public static bool IsValidIsoCountryCode(ReadOnlySpan<char> value, bool ignoreCase)
   {
      if (value.Length != 2)
      {
         return false;
      }

      var c0 = value[0];
      var c1 = value[1];

      if (ignoreCase)
      {
         if (!char.IsAsciiLetter(c0) || !char.IsAsciiLetter(c1))
         {
            return false;
         }
      }
      else if (!char.IsAsciiLetterUpper(c0) || !char.IsAsciiLetterUpper(c1))
      {
         return false;
      }

      if (KnownIsoCountryCodes.Count > 0)
      {
         return KnownIsoCountryCodes.GetAlternateLookup<ReadOnlySpan<char>>().Contains(value);
      }

      c0 = char.ToUpperInvariant(c0);
      c1 = char.ToUpperInvariant(c1);

      if (c0 == 'X' || (c0 == 'Q' && c1 >= 'M' && c1 <= 'Z') || (c0 == 'A' && c1 == 'A') || (c0 == 'Z' && c1 == 'Z'))
      {
         return false;
      }

      return true;
   }

   /// <summary>Validates ISO 4217 three-letter currency code against assigned currency codes.</summary>
   public static bool IsValidIsoCurrencyCode(ReadOnlySpan<char> value, bool ignoreCase)
   {
      if (value.Length != 3)
      {
         return false;
      }

      for (var i = 0; i < 3; i++)
      {
         var c = value[i];

         if (ignoreCase)
         {
            if (!char.IsAsciiLetter(c))
            {
               return false;
            }
         }
         else if (!char.IsAsciiLetterUpper(c))
         {
            return false;
         }
      }

      if (KnownIsoCurrencyCodes.Count > 0)
      {
         return KnownIsoCurrencyCodes.GetAlternateLookup<ReadOnlySpan<char>>().Contains(value);
      }

      return true;
   }

   /// <summary>Validates a BCP-47 language tag (primary subtag plus optional script, region, and variant subtags).</summary>
   public static bool IsValidBcp47Language(ReadOnlySpan<char> value)
   {
      if (value.Length < 2 || value.Length > 35)
      {
         return false;
      }

      var start = 0;
      var subtagIndex = 0;

      while (start <= value.Length)
      {
         var dash = value[start..].IndexOf('-');
         var segment = dash < 0 ? value[start..] : value.Slice(start, dash);

         if (segment.Length == 0 || segment.Length > 8)
         {
            return false;
         }

         if (subtagIndex == 0)
         {
            if (segment.Length < 2 || segment.Length > 3)
            {
               return false;
            }

            if (!IsAlpha(segment, allowUnicode: false))
            {
               return false;
            }
         }
         else if (!IsAlphaNumeric(segment, allowUnicode: false))
         {
            return false;
         }

         if (dash < 0)
         {
            break;
         }

         start += dash + 1;
         subtagIndex++;

         if (start == value.Length)
         {
            return false;
         }
      }

      return true;
   }

   private static int CountRunes(ReadOnlySpan<char> value)
   {
      var count = 0;
      var i = 0;

      while (i < value.Length)
      {
         if (char.IsHighSurrogate(value[i]) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
         {
            i += 2;
         }
         else
         {
            i++;
         }

         count++;
      }

      return count;
   }

   private static int Base64CharValue(char c)
   {
      if (c >= 'A' && c <= 'Z')
      {
         return c - 'A';
      }

      if (c >= 'a' && c <= 'z')
      {
         return c - 'a' + 26;
      }

      if (c >= '0' && c <= '9')
      {
         return c - '0' + 52;
      }

      return c == '+' ? 62 : 63;
   }

   private static int Base64UrlCharValue(char c)
   {
      if (c >= 'A' && c <= 'Z')
      {
         return c - 'A';
      }

      if (c >= 'a' && c <= 'z')
      {
         return c - 'a' + 26;
      }

      if (c >= '0' && c <= '9')
      {
         return c - '0' + 52;
      }

      return c == '-' ? 62 : 63;
   }

   private static FrozenSet<string> BuildKnownCountryCodes()
   {
      var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

      foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
      {
         if (string.IsNullOrEmpty(culture.Name))
         {
            continue;
         }

         try
         {
            var region = new RegionInfo(culture.Name);
            var iso = region.TwoLetterISORegionName;

            if (iso.Length == 2 && char.IsAsciiLetter(iso[0]) && char.IsAsciiLetter(iso[1]))
            {
               codes.Add(iso.ToUpperInvariant());
            }
         }
         catch (ArgumentException)
         {
            // ignored
         }
      }

      return codes.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
   }

   private static FrozenSet<string> BuildKnownCurrencyCodes()
   {
      var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

      foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
      {
         if (string.IsNullOrEmpty(culture.Name))
         {
            continue;
         }

         try
         {
            var region = new RegionInfo(culture.Name);
            var iso = region.ISOCurrencySymbol;

            if (iso.Length == 3
               && char.IsAsciiLetter(iso[0])
               && char.IsAsciiLetter(iso[1])
               && char.IsAsciiLetter(iso[2]))
            {
               codes.Add(iso.ToUpperInvariant());
            }
         }
         catch (ArgumentException)
         {
            // ignored
         }
      }

      if (codes.Count > 0)
      {
         codes.Add("XAU");
         codes.Add("XAG");
         codes.Add("XPT");
         codes.Add("XPD");
         codes.Add("XDR");
      }

      return codes.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
   }

   private static bool TryReadSemVerNumeric(ReadOnlySpan<char> value, ref int pos)
   {
      var start = pos;

      while (pos < value.Length && char.IsAsciiDigit(value[pos]))
      {
         pos++;
      }

      var len = pos - start;

      if (len == 0)
      {
         return false;
      }

      if (len > 1 && value[start] == '0')
      {
         return false;
      }

      return true;
   }

   private static bool TryReadSemVerIdentifiers(
      ReadOnlySpan<char> value,
      ref int pos,
      bool rejectLeadingZeroNumeric,
      bool stopAtPlus)
   {
      while (true)
      {
         var start = pos;
         var allDigits = true;

         while (pos < value.Length)
         {
            var c = value[pos];

            if (c == '.' || (stopAtPlus && c == '+'))
            {
               break;
            }

            if (char.IsAsciiDigit(c))
            {
               pos++;
            }
            else if (char.IsAsciiLetter(c) || c == '-')
            {
               allDigits = false;
               pos++;
            }
            else
            {
               return false;
            }
         }

         var len = pos - start;

         if (len == 0)
         {
            return false;
         }

         if (rejectLeadingZeroNumeric && allDigits && len > 1 && value[start] == '0')
         {
            return false;
         }

         if (pos >= value.Length || (stopAtPlus && value[pos] == '+'))
         {
            return true;
         }

         if (value[pos] != '.')
         {
            return false;
         }

         pos++;
      }
   }
}
