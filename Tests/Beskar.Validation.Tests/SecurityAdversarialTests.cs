using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Engine;
using Beskar.Validation.Helpers;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class SecurityAdversarialTests
{
   [Test]
   public async Task UrlBlocksTrailingDotLocalhostAndAllSsrfBypassVectors()
   {
      string[] blockedUrls =
      [
         "https://localhost/hook",
         "https://localhost./hook",
         "https://LOCALHOST../hook",
         "https://sub.localhost./hook",
         "https://localhost.localdomain/hook",
         "https://sub.localhost.localdomain./hook",
         "https://ip6-localhost/hook",
         "https://ip6-loopback/hook",
         "https://127.0.0.1/hook",
         "https://127.1/hook",
         "https://2130706433/hook",
         "https://0x7f000001/hook",
         "https://0.0.0.0/hook",
         "https://10.0.0.1/hook",
         "https://100.64.0.1/hook",
         "https://169.254.169.254/latest/meta-data",
         "https://172.16.0.1/hook",
         "https://192.168.1.1/hook",
         "https://192.0.2.1/hook",
         "https://198.18.0.1/hook",
         "https://198.51.100.1/hook",
         "https://203.0.113.1/hook",
         "https://224.0.0.1/hook",
         "https://240.0.0.1/hook",
         "https://255.255.255.255/hook",
         "https://[::1]/hook",
         "https://[::]/hook",
         "https://[::ffff:127.0.0.1]/hook",
         "https://[::ffff:169.254.169.254]/hook",
         "https://[::127.0.0.1]/hook",
         "https://[::10.0.0.1]/hook",
         "https://[::ffff:0:127.0.0.1]/hook",
         "https://[64:ff9b::10.0.0.1]/hook",
         "https://[64:ff9b::127.0.0.1]/hook",
         "https://[2002:7f00:0001::]/hook",
         "https://[2001:db8::1]/hook",
         "https://[2001::1]/hook",
         "https://[100::1]/hook",
         "https://[fc00::1]/hook",
         "https://[fd12:3456::1]/hook",
         "https://[fe80::1]/hook",
         "https://[ff02::1]/hook",
         "https://user:pass@example.com/hook",
         "https://@example.com/hook",
         "//evil.com/hook"
      ];

      for (var i = 0; i < blockedUrls.Length; i++)
      {
         var valid = ValidationNetworkHelpers.IsValidUrl(
            blockedUrls[i],
            UriConstraintKind.HttpsOnly,
            disallowLocalhost: true,
            disallowPrivateIp: true,
            disallowUserInfo: true);

         await Assert.That(valid).IsFalse();
      }

      await Assert.That(ValidationNetworkHelpers.IsValidUrl("https://example.com/webhooks", UriConstraintKind.HttpsOnly, true, true, true)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidUrl("https://8.8.8.8/dns-query", UriConstraintKind.HttpsOnly, true, true, true)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidUrl("https://[2606:4700:4700::1111]/dns-query", UriConstraintKind.HttpsOnly, true, true, true)).IsTrue();
   }

   [Test]
   public async Task RelativeUrlBlocksProtocolRelativeAndBackslashOpenRedirects()
   {
      string[] openRedirects =
      [
         "//evil.com/phish",
         "/\\evil.com/phish",
         "\\/evil.com/phish",
         "\\evil.com\\share",
         "/safe/..\\evil"
      ];

      for (var i = 0; i < openRedirects.Length; i++)
      {
         await Assert.That(ValidationNetworkHelpers.IsValidUrl(openRedirects[i], UriConstraintKind.Relative, false, false, false)).IsFalse();
         await Assert.That(ValidationNetworkHelpers.IsValidUrl(openRedirects[i], UriConstraintKind.RelativeOrAbsolute, false, false, false)).IsFalse();
      }

      await Assert.That(ValidationNetworkHelpers.IsValidUrl("/api/v1/orders?page=2", UriConstraintKind.Relative, false, false, false)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidUrl("/dashboard", UriConstraintKind.RelativeOrAbsolute, false, false, false)).IsTrue();
   }

   [Test]
   public async Task IpAddressRejectsLegacyNonDottedQuadOctalZoneIdsAndReservedRanges()
   {
      string[] malformedOrUnsafe =
      [
         "127.1",
         "2130706433",
         "42",
         "0177.0.0.1",
         "010.0.0.1",
         "1.2.3.04",
         "fe80::1%eth0",
         "::1%1",
         "::127.0.0.1",
         "::ffff:127.0.0.1",
         "64:ff9b::127.0.0.1",
         "2002:7f00:0001::",
         "198.18.0.1",
         "192.0.2.1",
         "198.51.100.1",
         "203.0.113.1",
         "240.0.0.1",
         "255.255.255.255",
         "2001:db8::1",
         "100::1"
      ];

      for (var i = 0; i < malformedOrUnsafe.Length; i++)
      {
         await Assert.That(ValidationNetworkHelpers.IsValidIpAddress(
            malformedOrUnsafe[i],
            IpAddressFamily.Any,
            disallowLoopback: true,
            disallowPrivate: true,
            disallowMulticast: true)).IsFalse();
      }

      await Assert.That(ValidationNetworkHelpers.IsValidIpAddress("1.1.1.1", IpAddressFamily.IPv4, true, true, true)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidIpAddress("2606:4700:4700::1111", IpAddressFamily.IPv6, true, true, true)).IsTrue();
   }

   [Test]
   public async Task Base64UrlRejectsNonCanonicalTrailingPaddingBits()
   {
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YQ")).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YQ==")).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YWI")).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YWI=")).IsTrue();

      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YR")).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YR==")).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YWJ")).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidBase64Url("YWJ=")).IsFalse();
   }

   [Test]
   public async Task NoControlCharsRejectsUnicodeLineAndParagraphSeparators()
   {
      await Assert.That(ValidationStringHelpers.HasNoControlChars("hello\u2028world", allowTab: true, allowNewLines: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.HasNoControlChars("hello\u2029world", allowTab: true, allowNewLines: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.HasNoControlChars("hello\u0085world", allowTab: true, allowNewLines: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.HasNoControlChars("hello\u0085world", allowTab: true, allowNewLines: true)).IsFalse();
      await Assert.That(ValidationStringHelpers.HasNoControlChars("line1\nline2", allowTab: true, allowNewLines: true)).IsTrue();
   }

   [Test]
   public async Task IsoCountryAndCurrencyCodesValidateKnownAssignedCodes()
   {
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode("US", ignoreCase: false)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode("DE", ignoreCase: false)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode("de", ignoreCase: true)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode("de", ignoreCase: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode("QJ", ignoreCase: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidIsoCountryCode("XX", ignoreCase: false)).IsFalse();

      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("USD", ignoreCase: false)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("EUR", ignoreCase: false)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("XAU", ignoreCase: false)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("eur", ignoreCase: true)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("eur", ignoreCase: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("ZZZ", ignoreCase: false)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidIsoCurrencyCode("QWE", ignoreCase: false)).IsFalse();
   }

   [Test]
   public async Task FinancialHelpersRejectInvalidIbanCheckDigitsAndHandleLongMinValueMultipleOf()
   {
      await Assert.That(ValidationFinancialHelpers.IsValidIban("DE00370400440532013000", allowSpaces: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidIban("DE01370400440532013000", allowSpaces: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidIban("DE99370400440532013000", allowSpaces: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidIban("DE89 3704 0044 0532 0130 00", allowSpaces: true)).IsTrue();

      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(long.MinValue, -1)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(long.MinValue, 1)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(long.MinValue, 0)).IsFalse();
   }

   [Test]
   public async Task TemporalHelpersClampExtremeWindowsAndRejectNegativeDurations()
   {
      var clock = new TestClock(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

      await Assert.That(ValidationTemporalHelpers.IsWithinPast(clock.GetUtcNow(), clock, -10)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(clock.GetUtcNow(), clock, -10)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinPast(DateTimeOffset.MinValue, clock, long.MaxValue)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(DateTimeOffset.MaxValue, clock, long.MaxValue)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInPast(clock.GetUtcNow().AddMinutes(-1), clock, int.MaxValue)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInFuture(clock.GetUtcNow().AddMinutes(1), clock, int.MaxValue)).IsTrue();
   }

   [Test]
   public async Task FloatingPointNanFailsClosedAcrossRangeAndSignRules()
   {
      var nanModel = new HardenedEdgeCaseModel
      {
         Score = double.NaN,
         Gain = float.NaN
      };

      using var result = nanModel.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.Count).IsEqualTo(2);
      await Assert.That(result.Errors[0].PropertyPath).IsEqualTo("Score");
      await Assert.That(result.Errors[1].PropertyPath).IsEqualTo("Gain");
   }
}
