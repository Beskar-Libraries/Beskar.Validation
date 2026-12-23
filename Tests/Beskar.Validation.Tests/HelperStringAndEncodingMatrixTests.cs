using System.Net;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Helpers;

namespace Beskar.Validation.Tests;

public sealed class HelperStringAndEncodingMatrixTests
{
   [Test]
   [Arguments("", StringLengthMode.Utf16Chars, 0)]
   [Arguments("", StringLengthMode.Utf8Bytes, 0)]
   [Arguments("", StringLengthMode.UnicodeRunes, 0)]
   [Arguments("hello", StringLengthMode.Utf16Chars, 5)]
   [Arguments("hello", StringLengthMode.Utf8Bytes, 5)]
   [Arguments("hello", StringLengthMode.UnicodeRunes, 5)]
   [Arguments("caf\u00E9", StringLengthMode.Utf16Chars, 4)]
   [Arguments("caf\u00E9", StringLengthMode.Utf8Bytes, 5)]
   [Arguments("caf\u00E9", StringLengthMode.UnicodeRunes, 4)]
   [Arguments("\u20AC", StringLengthMode.Utf16Chars, 1)]
   [Arguments("\u20AC", StringLengthMode.Utf8Bytes, 3)]
   [Arguments("\u20AC", StringLengthMode.UnicodeRunes, 1)]
   [Arguments("\U0001F680", StringLengthMode.Utf16Chars, 2)]
   [Arguments("\U0001F680", StringLengthMode.Utf8Bytes, 4)]
   [Arguments("\U0001F680", StringLengthMode.UnicodeRunes, 1)]
   [Arguments("a\U0001F680b\u00E9", StringLengthMode.Utf16Chars, 5)]
   [Arguments("a\U0001F680b\u00E9", StringLengthMode.Utf8Bytes, 8)]
   [Arguments("a\U0001F680b\u00E9", StringLengthMode.UnicodeRunes, 4)]
   [Arguments("abc", (StringLengthMode)99, 3)]
   public async Task MeasureLengthComputesExpectedCountAcrossModes(string input, StringLengthMode mode, int expected)
   {
      var actual = ValidationStringHelpers.MeasureLength(input.AsSpan(), mode);
      await Assert.That(actual).IsEqualTo(expected);
   }

   [Test]
   public async Task MeasureLengthCountsUnpairedSurrogatesSafely()
   {
      var loneHigh = new string(['\uD800']);
      var loneLow = new string(['\uDC00']);
      var reversed = new string(['\uDC00', '\uD800']);

      await Assert.That(ValidationStringHelpers.MeasureLength(loneHigh.AsSpan(), StringLengthMode.UnicodeRunes)).IsEqualTo(1);
      await Assert.That(ValidationStringHelpers.MeasureLength(loneLow.AsSpan(), StringLengthMode.UnicodeRunes)).IsEqualTo(1);
      await Assert.That(ValidationStringHelpers.MeasureLength(reversed.AsSpan(), StringLengthMode.UnicodeRunes)).IsEqualTo(2);
   }

   [Test]
   public async Task TrySpanParseHandlesStandardAndExplicitISpanParsableTypes()
   {
      await Assert.That(ValidationStringHelpers.TrySpanParse<int>("42".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<int>("-2147483648".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<int>("42.5".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.TrySpanParse<decimal>("123.45".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<decimal>("123.45.67".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.TrySpanParse<Guid>("550e8400-e29b-41d4-a716-446655440000".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<Guid>("not-a-guid".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.TrySpanParse<DateOnly>("2026-05-15".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<DateOnly>("2026-02-30".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.TrySpanParse<char>("X".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<char>("XY".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.TrySpanParse<IPAddress>("192.0.2.1".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<IPAddress>("999.0.0.1".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.TrySpanParse<IPNetwork>("10.0.0.0/8".AsSpan())).IsTrue();
      await Assert.That(ValidationStringHelpers.TrySpanParse<IPNetwork>("10.0.0.0/99".AsSpan())).IsFalse();
   }

   [Test]
   [Arguments("", false, true)]
   [Arguments("", true, true)]
   [Arguments("Hello, World! ~", false, true)]
   [Arguments("Hello, World! ~", true, true)]
   [Arguments("\0abc", false, true)]
   [Arguments("\0abc", true, false)]
   [Arguments("a\tb", false, true)]
   [Arguments("a\tb", true, false)]
   [Arguments("a\nb", false, true)]
   [Arguments("a\nb", true, false)]
   [Arguments("a\u007Fb", false, true)]
   [Arguments("a\u007Fb", true, false)]
   [Arguments("caf\u00E9", false, false)]
   [Arguments("caf\u00E9", true, false)]
   [Arguments("\u0080", false, false)]
   public async Task IsAsciiEnforcesSevenBitAndPrintableBounds(string value, bool printableOnly, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsAscii(value.AsSpan(), printableOnly)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("", false, true)]
   [Arguments("", true, true)]
   [Arguments("AbCdEfZ", false, true)]
   [Arguments("AbCdEfZ", true, true)]
   [Arguments("abc1", false, false)]
   [Arguments("abc1", true, false)]
   [Arguments("M\u00FCller", false, false)]
   [Arguments("M\u00FCller", true, true)]
   [Arguments("\u0391\u03B2\u0416\u6F22", true, true)]
   [Arguments("\U00010400", true, true)]
   [Arguments("a b", true, false)]
   [Arguments("a-b", false, false)]
   public async Task IsAlphaHandlesAsciiAndUnicodeLetters(string value, bool allowUnicode, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsAlpha(value.AsSpan(), allowUnicode)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("", false, true)]
   [Arguments("Abc123", false, true)]
   [Arguments("Abc123", true, true)]
   [Arguments("M\u00FCller99", false, false)]
   [Arguments("M\u00FCller99", true, true)]
   [Arguments("abc_123", false, false)]
   [Arguments("abc_123", true, false)]
   [Arguments("\u0661\u0662\u0663", false, false)]
   [Arguments("\u0661\u0662\u0663", true, true)]
   public async Task IsAlphaNumericHandlesAsciiAndUnicodeLettersOrDigits(string value, bool allowUnicode, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsAlphaNumeric(value.AsSpan(), allowUnicode)).IsEqualTo(expected);
   }

   [Test]
   public async Task IsAlphaAndAlphaNumericRejectUnpairedSurrogates()
   {
      var loneHigh = new string(['\uD800']);
      var loneLow = new string(['\uDC00']);

      await Assert.That(ValidationStringHelpers.IsAlpha(loneHigh.AsSpan(), allowUnicode: true)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsAlpha(loneLow.AsSpan(), allowUnicode: true)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsAlphaNumeric(loneHigh.AsSpan(), allowUnicode: true)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsAlphaNumeric(loneLow.AsSpan(), allowUnicode: true)).IsFalse();
   }

   [Test]
   [Arguments("", true)]
   [Arguments("0123456789", true)]
   [Arguments("-123", false)]
   [Arguments("12.3", false)]
   [Arguments("12 3", false)]
   [Arguments("\u0660\u0661", false)]
   [Arguments("\uFF10\uFF11", false)]
   public async Task IsDigitsOnlyEnforcesAsciiDigits(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsDigitsOnly(value.AsSpan())).IsEqualTo(expected);
   }

   [Test]
   [Arguments("", true)]
   [Arguments("Beskar-123!", true)]
   [Arguments("a b", false)]
   [Arguments("a\tb", false)]
   [Arguments("a\rb", false)]
   [Arguments("a\nb", false)]
   [Arguments("a\u00A0b", false)]
   [Arguments("a\u2003b", false)]
   [Arguments("a\u3000b", false)]
   public async Task HasNoWhitespaceRejectsAsciiAndUnicodeWhitespace(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.HasNoWhitespace(value.AsSpan())).IsEqualTo(expected);
   }

   [Test]
   [Arguments("", false, false, true)]
   [Arguments("Normal text 123", false, false, true)]
   [Arguments("a\tb", false, false, false)]
   [Arguments("a\tb", true, false, true)]
   [Arguments("a\nb", false, false, false)]
   [Arguments("a\nb", false, true, true)]
   [Arguments("a\r\nb", false, true, true)]
   [Arguments("a\u2028b", false, false, false)]
   [Arguments("a\u2028b", false, true, true)]
   [Arguments("a\u2029b", false, false, false)]
   [Arguments("a\u2029b", false, true, true)]
   [Arguments("a\0b", true, true, false)]
   [Arguments("a\u001Bb", true, true, false)]
   [Arguments("a\u007Fb", true, true, false)]
   [Arguments("a\u0085b", true, true, false)]
   public async Task HasNoControlCharsHonorsTabAndNewLineFlags(string value, bool allowTab, bool allowNewLines, bool expected)
   {
      await Assert.That(ValidationStringHelpers.HasNoControlChars(value.AsSpan(), allowTab, allowNewLines)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("", true)]
   [Arguments("a", true)]
   [Arguments("a b", true)]
   [Arguments(" a", false)]
   [Arguments("a ", false)]
   [Arguments("\ta", false)]
   [Arguments("a\n", false)]
   [Arguments("\u00A0a", false)]
   [Arguments("a\u00A0", false)]
   public async Task IsTrimmedChecksLeadingAndTrailingWhitespace(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsTrimmed(value.AsSpan())).IsEqualTo(expected);
   }

   [Test]
   [Arguments("550e8400-e29b-41d4-a716-446655440000", 0, true, true)]
   [Arguments("550e8400-e29b-41d4-a716-446655440000", 4, true, true)]
   [Arguments("550e8400-e29b-41d4-a716-446655440000", 7, true, false)]
   [Arguments("018f6b1c-8c1a-7c30-8f34-5f0d5a4b1234", 7, true, true)]
   [Arguments("018f6b1c-8c1a-7c30-0f34-5f0d5a4b1234", 7, true, false)]
   [Arguments("018f6b1c-8c1a-7c30-cf34-5f0d5a4b1234", 7, true, false)]
   [Arguments("00000000-0000-0000-0000-000000000000", 0, false, true)]
   [Arguments("00000000-0000-0000-0000-000000000000", 0, true, false)]
   [Arguments("550e8400e29b41d4a716446655440000", 4, true, true)]
   [Arguments("{550e8400-e29b-41d4-a716-446655440000}", 4, true, true)]
   [Arguments(" 550e8400-e29b-41d4-a716-446655440000", 0, false, false)]
   [Arguments("550e8400-e29b-41d4-a716-446655440000 ", 0, false, false)]
   [Arguments("", 0, false, false)]
   [Arguments("not-a-guid", 0, false, false)]
   public async Task IsValidGuidEnforcesFormatVersionVariantAndEmptyRules(string value, int requiredVersion, bool disallowEmpty, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidGuid(value.AsSpan(), requiredVersion, disallowEmpty)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("SGVsbG8=", true)]
   [Arguments("SGVsbG8h", true)]
   [Arguments("YQ==", true)]
   [Arguments("YWI=", true)]
   [Arguments("YWJj", true)]
   [Arguments("+/9=", false)]
   [Arguments("+/8=", true)]
   [Arguments("YR==", false)]
   [Arguments("YWJ=", false)]
   [Arguments("", false)]
   [Arguments("SGVsbG8", false)]
   [Arguments("====", false)]
   [Arguments("Y===", false)]
   [Arguments("SGVs-G8=", false)]
   [Arguments("SGVs_G8=", false)]
   [Arguments("SGVs bG8=", false)]
   public async Task IsValidBase64EnforcesAlphabetLengthAndCanonicalPaddingBits(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidBase64(value.AsSpan())).IsEqualTo(expected);
   }

   [Test]
   [Arguments("SGVsbG8", true)]
   [Arguments("SGVsbG8=", true)]
   [Arguments("YQ", true)]
   [Arguments("YQ==", true)]
   [Arguments("YWI", true)]
   [Arguments("YWI=", true)]
   [Arguments("-_8", true)]
   [Arguments("-_8=", true)]
   [Arguments("-_9", false)]
   [Arguments("YR", false)]
   [Arguments("YR==", false)]
   [Arguments("", false)]
   [Arguments("A", false)]
   [Arguments("A===", false)]
   [Arguments("YQ=", false)]
   [Arguments("SGVs+G8", false)]
   [Arguments("SGVs/G8", false)]
   [Arguments("==", false)]
   public async Task IsValidBase64UrlEnforcesAlphabetLengthPaddingAndCanonicalBits(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidBase64Url(value.AsSpan())).IsEqualTo(expected);
   }

   [Test]
   [Arguments("0a1B2c3D", true, false, true)]
   [Arguments("0a1B2c3D", false, false, true)]
   [Arguments("abc", true, false, false)]
   [Arguments("abc", false, false, true)]
   [Arguments("0xdeadBEEF", true, true, true)]
   [Arguments("0XdeadBEEF", true, true, true)]
   [Arguments("0xdeadBEEF", true, false, false)]
   [Arguments("0xabc", true, true, false)]
   [Arguments("0xabc", false, true, true)]
   [Arguments("0x", false, true, false)]
   [Arguments("", false, false, false)]
   [Arguments("0x123g", false, true, false)]
   public async Task IsValidHexEnforcesLengthPrefixAndHexAlphabet(string value, bool requireEvenLength, bool allowPrefix, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidHex(value.AsSpan(), requireEvenLength, allowPrefix)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("{\"a\":1}", true, 32, true)]
   [Arguments("{\"a\":1}", false, 32, true)]
   [Arguments("[1,2,3]", false, 32, true)]
   [Arguments("[1,2,3]", true, 32, false)]
   [Arguments("\"hello\"", false, 32, true)]
   [Arguments("\"hello\"", true, 32, false)]
   [Arguments("123", false, 32, true)]
   [Arguments("true", false, 32, true)]
   [Arguments("null", false, 32, true)]
   [Arguments("", false, 32, false)]
   [Arguments("   ", false, 32, false)]
   [Arguments("{\"a\":1,}", true, 32, false)]
   [Arguments("{\"a\":1}/*comment*/", true, 32, false)]
   [Arguments("{\"a\":1}{\"b\":2}", true, 32, false)]
   [Arguments("{\"a\":{\"b\":1}}", true, 2, true)]
   [Arguments("{\"a\":{\"b\":{\"c\":1}}}", true, 2, false)]
   [Arguments("{\"emoji\":\"\U0001F680\"}", true, 0, true)]
   public async Task IsValidJsonEnforcesStructureDepthAndNoTrailingData(string value, bool requireObject, int maxDepth, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidJson(value.AsSpan(), requireObject, maxDepth)).IsEqualTo(expected);
   }

   [Test]
   public async Task IsValidJsonHandlesLargePayloadsAndRejectsUnpairedSurrogates()
   {
      var largePayload = "{\"payload\":\"" + new string('a', 1024) + "\"}";
      var invalidLarge = "{\"payload\":\"" + new string('a', 1024);
      var loneSurrogate = "{\"bad\":\"" + new string(['\uD800']) + "\"}";

      await Assert.That(ValidationStringHelpers.IsValidJson(largePayload.AsSpan(), requireObject: true, maxDepth: 16)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidJson(invalidLarge.AsSpan(), requireObject: true, maxDepth: 16)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidJson(loneSurrogate.AsSpan(), requireObject: true, maxDepth: 16)).IsFalse();
   }

   [Test]
   [Arguments("a", false, true)]
   [Arguments("hello-world-123", false, true)]
   [Arguments("hello_world_123", true, true)]
   [Arguments("hello_world", false, false)]
   [Arguments("Hello-World", false, false)]
   [Arguments("-leading", false, false)]
   [Arguments("trailing-", false, false)]
   [Arguments("double--dash", false, false)]
   [Arguments("mixed-_sep", true, false)]
   [Arguments("_leading", true, false)]
   [Arguments("trailing_", true, false)]
   [Arguments("", false, false)]
   public async Task IsValidSlugEnforcesLowercaseUrlSafeFormat(string value, bool allowUnderscore, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidSlug(value.AsSpan(), allowUnderscore)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("0.0.0", true)]
   [Arguments("1.0.0", true)]
   [Arguments("11.2.30", true)]
   [Arguments("1.0.0-alpha", true)]
   [Arguments("1.0.0-alpha.1", true)]
   [Arguments("1.0.0-0.3.7", true)]
   [Arguments("1.0.0-x.7.z.92", true)]
   [Arguments("1.0.0-alpha-1.0a", true)]
   [Arguments("1.0.0+20130313144700", true)]
   [Arguments("1.0.0+001", true)]
   [Arguments("1.0.0-beta+exp.sha.5114f85", true)]
   [Arguments("1.0.0-rc.1+build-01.2026", true)]
   [Arguments("01.0.0", false)]
   [Arguments("1.01.0", false)]
   [Arguments("1.0.01", false)]
   [Arguments("1.0", false)]
   [Arguments("1.0.0.0", false)]
   [Arguments("v1.0.0", false)]
   [Arguments("1.0.0-01", false)]
   [Arguments("1.0.0-alpha.01", false)]
   [Arguments("1.0.0-", false)]
   [Arguments("1.0.0+", false)]
   [Arguments("1.0.0-alpha..1", false)]
   [Arguments("1.0.0+build..1", false)]
   [Arguments("1.0.0+build+extra", false)]
   [Arguments("1.0.0-alpha_1", false)]
   [Arguments("", false)]
   public async Task IsValidSemVerMatchesSemVer200Specification(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidSemVer(value.AsSpan())).IsEqualTo(expected);
   }

   [Test]
   [Arguments("US", false, true)]
   [Arguments("DE", false, true)]
   [Arguments("JP", false, true)]
   [Arguments("GB", false, true)]
   [Arguments("AU", false, true)]
   [Arguments("BR", false, true)]
   [Arguments("de", false, false)]
   [Arguments("de", true, true)]
   [Arguments("Us", true, true)]
   [Arguments("ZZ", true, false)]
   [Arguments("XX", true, false)]
   [Arguments("AA", true, false)]
   [Arguments("U", true, false)]
   [Arguments("USA", true, false)]
   [Arguments("12", true, false)]
   [Arguments("", true, false)]
   public async Task IsValidIsoCountryCodeValidatesAssignedAlpha2Codes(string value, bool ignoreCase, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode(value.AsSpan(), ignoreCase)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("USD", false, true)]
   [Arguments("EUR", false, true)]
   [Arguments("GBP", false, true)]
   [Arguments("JPY", false, true)]
   [Arguments("CHF", false, true)]
   [Arguments("XAU", false, true)]
   [Arguments("eur", false, false)]
   [Arguments("eur", true, true)]
   [Arguments("Usd", true, true)]
   [Arguments("ZZZ", true, false)]
   [Arguments("AAA", true, false)]
   [Arguments("US", true, false)]
   [Arguments("USDD", true, false)]
   [Arguments("123", true, false)]
   [Arguments("", true, false)]
   public async Task IsValidIsoCurrencyCodeValidatesAssignedAlpha3Codes(string value, bool ignoreCase, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode(value.AsSpan(), ignoreCase)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("en", true)]
   [Arguments("de-DE", true)]
   [Arguments("zh-Hans-CN", true)]
   [Arguments("es-419", true)]
   [Arguments("fil-PH", true)]
   [Arguments("en-US-u-ca-gregory", true)]
   [Arguments("en-x-custom-1", true)]
   [Arguments("en-a-ext-b-ext2", true)]
   [Arguments("e", false)]
   [Arguments("abcd", false)]
   [Arguments("en-", false)]
   [Arguments("-en", false)]
   [Arguments("en--US", false)]
   [Arguments("en-a", false)]
   [Arguments("en-a-b-val", false)]
   [Arguments("en-a-val-a-dup", false)]
   [Arguments("en-x", false)]
   [Arguments("en-123456789", false)]
   [Arguments("12-US", false)]
   [Arguments("en_US", false)]
   [Arguments("en-US-12345678-12345678-12345678-1234", false)]
   public async Task IsValidBcp47LanguageEnforcesSubtagAndExtensionSyntax(string value, bool expected)
   {
      await Assert.That(ValidationStringHelpers.IsValidBcp47Language(value.AsSpan())).IsEqualTo(expected);
   }
}
