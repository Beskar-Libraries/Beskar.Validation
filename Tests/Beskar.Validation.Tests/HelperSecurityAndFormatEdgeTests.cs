using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Helpers;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class HelperSecurityAndFormatEdgeTests
{
   [Test]
   public async Task UrlDisallowLocalhostRejectsUnspecifiedAndEmbeddedLoopbackAddresses()
   {
      string[] loopbackVectors =
      [
         "https://0.0.0.0/hook",
         "https://[::]/hook",
         "https://[::ffff:0.0.0.0]/hook",
         "https://[64:ff9b:1::127.0.0.1]/hook",
         "https://[2001:0000:4136:e378:8000:63bf:80ff:fffe]/hook"
      ];

      for (var i = 0; i < loopbackVectors.Length; i++)
      {
         var valid = ValidationNetworkHelpers.IsValidUrl(
            loopbackVectors[i],
            UriConstraintKind.HttpsOnly,
            disallowLocalhost: true,
            disallowPrivateIp: false,
            disallowUserInfo: true);

         await Assert.That(valid).IsFalse();
      }
   }

   [Test]
   public async Task IpAddressRejectsBracketedIpv6UnspecifiedLoopbackAndReservedIpv6Ranges()
   {
      await Assert.That(ValidationNetworkHelpers.IsValidIpAddress(
         "[2606:4700:4700::1111]",
         IpAddressFamily.IPv6,
         disallowLoopback: false,
         disallowPrivate: false,
         disallowMulticast: false)).IsFalse();

      await Assert.That(ValidationNetworkHelpers.IsValidIpAddress(
         "0.0.0.0",
         IpAddressFamily.IPv4,
         disallowLoopback: true,
         disallowPrivate: false,
         disallowMulticast: false)).IsFalse();

      await Assert.That(ValidationNetworkHelpers.IsValidIpAddress(
         "::",
         IpAddressFamily.IPv6,
         disallowLoopback: true,
         disallowPrivate: false,
         disallowMulticast: false)).IsFalse();

      string[] reservedIpv6 =
      [
         "3fff::1",
         "2001:10::1",
         "2001:20::1",
         "5f00::1"
      ];

      for (var i = 0; i < reservedIpv6.Length; i++)
      {
         await Assert.That(ValidationNetworkHelpers.IsValidIpAddress(
            reservedIpv6[i],
            IpAddressFamily.IPv6,
            disallowLoopback: false,
            disallowPrivate: true,
            disallowMulticast: false)).IsFalse();

         await Assert.That(ValidationNetworkHelpers.IsValidUrl(
            $"https://[{reservedIpv6[i]}]/hook",
            UriConstraintKind.HttpsOnly,
            disallowLocalhost: true,
            disallowPrivateIp: true,
            disallowUserInfo: true)).IsFalse();
      }
   }

   [Test]
   public async Task AlphaAndAlphaNumericSupportAstralUnicodeLettersAndRejectLoneSurrogates()
   {
      await Assert.That(ValidationStringHelpers.IsAlpha("\U00020BB7".AsSpan(), allowUnicode: true)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsAlpha("\U00010400".AsSpan(), allowUnicode: true)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsAlphaNumeric("\U00020BB7123".AsSpan(), allowUnicode: true)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsAlpha("\uD800".AsSpan(), allowUnicode: true)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsAlphaNumeric("\uD800".AsSpan(), allowUnicode: true)).IsFalse();
   }

   [Test]
   public async Task IsoCountryAndCurrencyCodesMatchOfficialStandardTables()
   {
      string[] officialCountries = ["AQ", "BV", "GS", "HM", "TF", "UM", "US", "DE"];

      for (var i = 0; i < officialCountries.Length; i++)
      {
         await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode(officialCountries[i].AsSpan(), ignoreCase: false)).IsTrue();
      }

      string[] nonCountryRegions = ["EZ", "UN", "XX", "ZZ"];

      for (var i = 0; i < nonCountryRegions.Length; i++)
      {
         await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode(nonCountryRegions[i].AsSpan(), ignoreCase: false)).IsFalse();
      }

      string[] officialCurrencies = ["USD", "EUR", "SLE", "ZWG", "CLF", "BOV", "XBA", "XSU", "XUA"];

      for (var i = 0; i < officialCurrencies.Length; i++)
      {
         await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode(officialCurrencies[i].AsSpan(), ignoreCase: false)).IsTrue();
      }
   }

   [Test]
   public async Task Bcp47LanguageRejectsDanglingSingletonsAndPhoneRejectsOuterWhitespaceAndZeroCountryCode()
   {
      await Assert.That(ValidationStringHelpers.IsValidBcp47Language("en-x".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidBcp47Language("en-a".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidBcp47Language("en-a-b".AsSpan())).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidBcp47Language("en-US-x-custom".AsSpan())).IsTrue();

      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber(" +1 555-123-4567 ".AsSpan(), requireE164: false)).IsFalse();
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber("+0001234567".AsSpan(), requireE164: false)).IsFalse();
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber("1234567---".AsSpan(), requireE164: false)).IsFalse();
   }

   [Test]
   public async Task GuidVersionValidationEnforcesRfc4122VariantBits()
   {
      await Assert.That(ValidationStringHelpers.IsValidGuid(
         "00000000-0000-4000-0000-000000000000".AsSpan(),
         requiredVersion: 4,
         disallowEmpty: true)).IsFalse();

      await Assert.That(ValidationStringHelpers.IsValidGuid(
         "00000000-0000-4000-f000-000000000000".AsSpan(),
         requiredVersion: 4,
         disallowEmpty: true)).IsFalse();

      await Assert.That(ValidationStringHelpers.IsValidGuid(
         Guid.NewGuid().ToString().AsSpan(),
         requiredVersion: 4,
         disallowEmpty: true)).IsTrue();

      await Assert.That(ValidationStringHelpers.IsValidGuid(
         Guid.CreateVersion7().ToString().AsSpan(),
         requiredVersion: 7,
         disallowEmpty: true)).IsTrue();
   }

   [Test]
   public async Task JsonValidationRejectsUnpairedUtf16Surrogates()
   {
      var invalidUtf16 = "\"bad\uD800surrogate\"";
      await Assert.That(ValidationStringHelpers.IsValidJson(invalidUtf16.AsSpan(), requireObject: false, maxDepth: 32)).IsFalse();
   }

   [Test]
   public async Task DoubleMultipleOfRejectsLargeStepDriftAndAcceptsExactLargeMultiples()
   {
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(1.0d, 2_000_000_000.0d)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(1_000_000_000.5d, 1_000_000_000.0d)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(100_000_000.3d, 0.1d)).IsTrue();
   }

   [Test]
   public async Task TemporalHelpersClampSafelyWithNonZeroOffsetTimeProvider()
   {
      var offsetNow = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.FromHours(5));
      var clock = new OffsetTestClock(offsetNow);
      var nearMaxSeconds = (DateTimeOffset.MaxValue.UtcTicks - offsetNow.UtcTicks) / TimeSpan.TicksPerSecond;

      var valid = ValidationTemporalHelpers.IsWithinFuture(offsetNow.AddHours(1), clock, nearMaxSeconds);
      await Assert.That(valid).IsTrue();
   }
}
