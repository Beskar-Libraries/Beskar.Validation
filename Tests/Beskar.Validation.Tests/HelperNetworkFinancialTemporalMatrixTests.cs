using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Helpers;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class HelperNetworkFinancialTemporalMatrixTests
{
   [Test]
   [Arguments("user@example.com", true, true)]
   [Arguments("first.last+tag@sub.example.co.uk", true, true)]
   [Arguments("!#$%&'*+-/=?^_`{|}~@example.org", true, true)]
   [Arguments("user@localhost", false, true)]
   [Arguments("user@localhost", true, false)]
   [Arguments("user@127.0.0.1", true, false)]
   [Arguments(".user@example.com", true, false)]
   [Arguments("user.@example.com", true, false)]
   [Arguments("a..b@example.com", true, false)]
   [Arguments("a@b@example.com", true, false)]
   [Arguments("@example.com", true, false)]
   [Arguments("user@", true, false)]
   [Arguments("user name@example.com", true, false)]
   [Arguments("user@exam_ple.com", true, false)]
   [Arguments("a@b.c", true, false)]
   [Arguments("", true, false)]
   public async Task IsValidEmailChecksLocalDomainAndTldConstraints(string value, bool requireTld, bool expected)
   {
      await Assert.That(ValidationNetworkHelpers.IsValidEmail(value.AsSpan(), requireTld)).IsEqualTo(expected);
   }

   [Test]
   public async Task IsValidEmailEnforcesRfc5321LengthLimits()
   {
      var maxLocal = new string('a', 64) + "@example.com";
      var overLocal = new string('a', 65) + "@example.com";
      var label63 = new string('b', 63);
      var total254 = new string('a', 60) + "@" + label63 + "." + label63 + "." + new string('c', 61) + ".com";
      var total255 = new string('a', 61) + "@" + label63 + "." + label63 + "." + new string('c', 61) + ".com";

      await Assert.That(ValidationNetworkHelpers.IsValidEmail(maxLocal.AsSpan(), true)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidEmail(overLocal.AsSpan(), true)).IsFalse();
      await Assert.That(total254.Length).IsEqualTo(254);
      await Assert.That(ValidationNetworkHelpers.IsValidEmail(total254.AsSpan(), true)).IsTrue();
      await Assert.That(total255.Length).IsEqualTo(255);
      await Assert.That(ValidationNetworkHelpers.IsValidEmail(total255.AsSpan(), true)).IsFalse();
   }

   [Test]
   [Arguments("example.com", true, true)]
   [Arguments("sub-1.example.co.uk", true, true)]
   [Arguments("xn--bcher-kva.example", true, true)]
   [Arguments("localhost", false, true)]
   [Arguments("localhost", true, false)]
   [Arguments(".example.com", true, false)]
   [Arguments("example.com.", true, false)]
   [Arguments("-bad.example.com", true, false)]
   [Arguments("bad-.example.com", true, false)]
   [Arguments("a..b.com", true, false)]
   [Arguments("host.123", true, false)]
   [Arguments("host.a", true, false)]
   [Arguments("bad_host.com", true, false)]
   [Arguments("", false, false)]
   public async Task IsValidHostnameEnforcesRfc1123LabelAndTldRules(string value, bool requireDot, bool expected)
   {
      await Assert.That(ValidationNetworkHelpers.IsValidHostname(value.AsSpan(), requireDot)).IsEqualTo(expected);
   }

   [Test]
   public async Task IsValidHostnameEnforcesLabel63AndTotal253Limits()
   {
      var label63 = new string('a', 63) + ".com";
      var label64 = new string('a', 64) + ".com";
      var host253 = new string('a', 63) + "." + new string('b', 63) + "." + new string('c', 63) + "." + new string('d', 57) + ".com";
      var host254 = new string('a', 63) + "." + new string('b', 63) + "." + new string('c', 63) + "." + new string('d', 58) + ".com";

      await Assert.That(ValidationNetworkHelpers.IsValidHostname(label63.AsSpan(), true)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidHostname(label64.AsSpan(), true)).IsFalse();
      await Assert.That(host253.Length).IsEqualTo(253);
      await Assert.That(ValidationNetworkHelpers.IsValidHostname(host253.AsSpan(), true)).IsTrue();
      await Assert.That(host254.Length).IsEqualTo(254);
      await Assert.That(ValidationNetworkHelpers.IsValidHostname(host254.AsSpan(), true)).IsFalse();
   }

   [Test]
   [Arguments("https://api.example.com/v1/items?email=a@b.com", UriConstraintKind.HttpsOnly, true, true, true, true)]
   [Arguments("http://api.example.com/v1", UriConstraintKind.HttpsOnly, true, true, true, false)]
   [Arguments("http://api.example.com/v1", UriConstraintKind.HttpOrHttps, true, true, true, true)]
   [Arguments("ftp://files.example.com/file.bin", UriConstraintKind.HttpOrHttps, true, true, true, false)]
   [Arguments("ftp://files.example.com/file.bin", UriConstraintKind.Absolute, true, true, true, true)]
   [Arguments("/relative/path?x=1", UriConstraintKind.Relative, false, false, false, true)]
   [Arguments("https://example.com", UriConstraintKind.Relative, false, false, false, false)]
   [Arguments("/relative/path", UriConstraintKind.RelativeOrAbsolute, true, true, true, true)]
   [Arguments("https://example.com/path", UriConstraintKind.RelativeOrAbsolute, true, true, true, true)]
   [Arguments("//evil.example.com/redirect", UriConstraintKind.Relative, false, false, false, false)]
   [Arguments("//evil.example.com/redirect", UriConstraintKind.RelativeOrAbsolute, false, false, false, false)]
   [Arguments("https://user:pass@example.com", UriConstraintKind.HttpsOnly, false, false, true, false)]
   [Arguments("https://@example.com", UriConstraintKind.HttpsOnly, false, false, true, false)]
   [Arguments("https://user@example.com", UriConstraintKind.HttpsOnly, false, false, false, true)]
   [Arguments("https://localhost/admin", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://api.localhost/admin", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://localhost./admin", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://localhost.localdomain/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://ip6-localhost/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://ip6-loopback/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://127.0.0.1/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://0.0.0.0/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://[::1]/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://[::]/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://[::ffff:127.0.0.1]/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://[64:ff9b::127.0.0.1]/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://[2002:7f00:0001::1]/", UriConstraintKind.HttpsOnly, true, false, true, false)]
   [Arguments("https://10.0.0.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://100.64.0.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://169.254.169.254/latest/meta-data/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://172.16.0.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://192.168.1.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://198.18.0.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://224.0.0.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://240.0.0.1/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://[fc00::1]/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://[fe80::1]/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://[2001:db8::1]/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://[ff02::1]/", UriConstraintKind.HttpsOnly, false, true, true, false)]
   [Arguments("https://93.184.216.34/ok", UriConstraintKind.HttpsOnly, true, true, true, true)]
   [Arguments("https://[2606:4700:4700::1111]/ok", UriConstraintKind.HttpsOnly, true, true, true, true)]
   [Arguments("https://example.com\\path", UriConstraintKind.HttpsOnly, false, false, false, false)]
   [Arguments("https://example.com/a b", UriConstraintKind.HttpsOnly, false, false, false, false)]
   [Arguments("https://example.com/\nheader", UriConstraintKind.HttpsOnly, false, false, false, false)]
   [Arguments("", UriConstraintKind.Absolute, false, false, false, false)]
   public async Task IsValidUrlEnforcesSchemeSsrfAndUserInfoDefenses(
      string value,
      UriConstraintKind kind,
      bool disallowLocalhost,
      bool disallowPrivateIp,
      bool disallowUserInfo,
      bool expected)
   {
      var actual = ValidationNetworkHelpers.IsValidUrl(value, kind, disallowLocalhost, disallowPrivateIp, disallowUserInfo);
      await Assert.That(actual).IsEqualTo(expected);
   }

   [Test]
   [Arguments("93.184.216.34", IpAddressFamily.Any, true, true, true, true)]
   [Arguments("93.184.216.34", IpAddressFamily.IPv4, true, true, true, true)]
   [Arguments("93.184.216.34", IpAddressFamily.IPv6, false, false, false, false)]
   [Arguments("2606:4700:4700::1111", IpAddressFamily.Any, true, true, true, true)]
   [Arguments("2606:4700:4700::1111", IpAddressFamily.IPv6, true, true, true, true)]
   [Arguments("2606:4700:4700::1111", IpAddressFamily.IPv4, false, false, false, false)]
   [Arguments("127.0.0.1", IpAddressFamily.IPv4, true, false, false, false)]
   [Arguments("127.0.0.1", IpAddressFamily.IPv4, false, false, false, true)]
   [Arguments("::1", IpAddressFamily.IPv6, true, false, false, false)]
   [Arguments("::ffff:127.0.0.1", IpAddressFamily.IPv6, true, false, false, false)]
   [Arguments("10.1.2.3", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("172.31.255.254", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("172.32.0.1", IpAddressFamily.IPv4, false, true, false, true)]
   [Arguments("192.168.0.1", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("100.127.255.254", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("100.128.0.1", IpAddressFamily.IPv4, false, true, false, true)]
   [Arguments("192.0.2.1", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("198.51.100.1", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("203.0.113.1", IpAddressFamily.IPv4, false, true, false, false)]
   [Arguments("224.0.0.251", IpAddressFamily.IPv4, false, false, true, false)]
   [Arguments("239.255.255.250", IpAddressFamily.IPv4, false, false, true, false)]
   [Arguments("ff02::1", IpAddressFamily.IPv6, false, false, true, false)]
   [Arguments("fc00::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("fd12:3456:789a::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("fe80::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("2001:db8::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("2001:2::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("2001:10::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("2001:20::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("3fff::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("5f00::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("100::1", IpAddressFamily.IPv6, false, true, false, false)]
   [Arguments("010.0.0.1", IpAddressFamily.IPv4, false, false, false, false)]
   [Arguments("1.2.3", IpAddressFamily.IPv4, false, false, false, false)]
   [Arguments("0x7f000001", IpAddressFamily.IPv4, false, false, false, false)]
   [Arguments("[::1]", IpAddressFamily.IPv6, false, false, false, false)]
   [Arguments("fe80::1%eth0", IpAddressFamily.IPv6, false, false, false, false)]
   [Arguments(" 93.184.216.34", IpAddressFamily.IPv4, false, false, false, false)]
   [Arguments("", IpAddressFamily.Any, false, false, false, false)]
   public async Task IsValidIpAddressEnforcesFamilyStrictQuadAndRangeChecks(
      string value,
      IpAddressFamily family,
      bool disallowLoopback,
      bool disallowPrivate,
      bool disallowMulticast,
      bool expected)
   {
      var actual = ValidationNetworkHelpers.IsValidIpAddress(value.AsSpan(), family, disallowLoopback, disallowPrivate, disallowMulticast);
      await Assert.That(actual).IsEqualTo(expected);
   }

   [Test]
   [Arguments("+14155552671", true, true)]
   [Arguments("+4915112345678", true, true)]
   [Arguments("+1234567", true, true)]
   [Arguments("+123456789012345", true, true)]
   [Arguments("+123456", true, false)]
   [Arguments("+1234567890123456", true, false)]
   [Arguments("+0123456789", true, false)]
   [Arguments("14155552671", true, false)]
   [Arguments("+1 415 555 2671", true, false)]
   [Arguments("+1 (415) 555-2671", false, true)]
   [Arguments("(415) 555-2671", false, true)]
   [Arguments("415.555.2671", false, true)]
   [Arguments("+49 30 1234567", false, true)]
   [Arguments("+ 49 30 1234567", false, false)]
   [Arguments("+0 415 555 2671", false, false)]
   [Arguments("() 555-2671", false, false)]
   [Arguments("((415)) 555-2671", false, false)]
   [Arguments("(415 555-2671", false, false)]
   [Arguments("415) 555-2671", false, false)]
   [Arguments("415--555-2671", false, false)]
   [Arguments("415-555-2671-", false, false)]
   [Arguments("+1+4155552671", false, false)]
   [Arguments("123456", false, false)]
   [Arguments("1234567890123456", false, false)]
   [Arguments("415-555-CALL", false, false)]
   [Arguments("", false, false)]
   public async Task IsValidPhoneNumberChecksE164AndFormattedConstraints(string value, bool requireE164, bool expected)
   {
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber(value.AsSpan(), requireE164)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("4111111111111111", CreditCardNetwork.Any, true, true)]
   [Arguments("4111 1111 1111 1111", CreditCardNetwork.Visa, true, true)]
   [Arguments("4111-1111-1111-1111", CreditCardNetwork.Visa, true, true)]
   [Arguments("4111 1111 1111 1111", CreditCardNetwork.Visa, false, false)]
   [Arguments("4111111111111112", CreditCardNetwork.Visa, true, false)]
   [Arguments("4222222222222", CreditCardNetwork.Visa, true, true)]
   [Arguments("5500000000000004", CreditCardNetwork.Mastercard, true, true)]
   [Arguments("2221000000000009", CreditCardNetwork.Mastercard, true, true)]
   [Arguments("2720999999999999", CreditCardNetwork.Mastercard, true, false)]
   [Arguments("378282246310005", CreditCardNetwork.Amex, true, true)]
   [Arguments("341111111111111", CreditCardNetwork.Amex, true, true)]
   [Arguments("341111111111112", CreditCardNetwork.Amex, true, false)]
   [Arguments("378282246310005", CreditCardNetwork.Visa, true, false)]
   [Arguments("6011111111111117", CreditCardNetwork.Discover, true, true)]
   [Arguments("6500000000000009", CreditCardNetwork.Discover, true, false)]
   [Arguments("6011111111111117", CreditCardNetwork.Mastercard, true, false)]
   [Arguments(" 4111111111111111", CreditCardNetwork.Any, true, false)]
   [Arguments("4111111111111111 ", CreditCardNetwork.Any, true, false)]
   [Arguments("411111111111", CreditCardNetwork.Any, true, false)]
   [Arguments("41111111111111111111", CreditCardNetwork.Any, true, false)]
   [Arguments("", CreditCardNetwork.Any, true, false)]
   public async Task IsValidCreditCardEnforcesLuhnSeparatorsAndNetworkPrefixes(
      string value,
      CreditCardNetwork network,
      bool allowSeparators,
      bool expected)
   {
      await Assert.That(ValidationFinancialHelpers.IsValidCreditCard(value.AsSpan(), network, allowSeparators)).IsEqualTo(expected);
   }

   [Test]
   [Arguments("DE89370400440532013000", false, true)]
   [Arguments("DE89 3704 0044 0532 0130 00", true, true)]
   [Arguments("DE89 3704 0044 0532 0130 00", false, false)]
   [Arguments("de89370400440532013000", false, true)]
   [Arguments("GB29NWBK60161331926819", false, true)]
   [Arguments("FR1420041010050500013M02606", false, true)]
   [Arguments("NL91ABNA0417164300", false, true)]
   [Arguments("BE68539007547034", false, true)]
   [Arguments("NO9386011117947", false, true)]
   [Arguments("CH9300762011623852957", false, true)]
   [Arguments("ES9121000418450200051332", false, true)]
   [Arguments("DE00370400440532013000", false, false)]
   [Arguments("DE01370400440532013000", false, false)]
   [Arguments("DE99370400440532013000", false, false)]
   [Arguments("DE88370400440532013000", false, false)]
   [Arguments("DE8937040044053201300", false, false)]
   [Arguments(" DE89370400440532013000", true, false)]
   [Arguments("DE89370400440532013000 ", true, false)]
   [Arguments("1289370400440532013000", false, false)]
   [Arguments("DEAB370400440532013000", false, false)]
   [Arguments("SHORT", false, false)]
   public async Task IsValidIbanEnforcesCountryLengthsCheckDigitsAndMod97(string value, bool allowSpaces, bool expected)
   {
      await Assert.That(ValidationFinancialHelpers.IsValidIban(value.AsSpan(), allowSpaces)).IsEqualTo(expected);
   }

   [Test]
   public async Task HasValidPrecisionScaleHandlesTrailingZerosNegativeAndBoundaryDecimals()
   {
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(123.45m, 5, 2, false)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(-123.45m, 5, 2, false)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(1234.56m, 5, 2, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(12.345m, 5, 2, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(12.3400m, 5, 2, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(12.3400m, 5, 2, true)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(0.000m, 5, 2, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(0.000m, 5, 2, true)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(0.00m, 5, 2, false)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(0.99m, 2, 2, false)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(1.00m, 2, 2, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(12345678901234567890.12m, 22, 2, false)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(1m, 0, 0, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(1m, 5, -1, false)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.HasValidPrecisionScale(1m, 2, 3, false)).IsFalse();
   }

   [Test]
   public async Task IsMultipleOfCoversDecimalDoubleAndLongEdgeCases()
   {
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(10.50m, 0.25m)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(-10.50m, 0.25m)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(10.51m, 0.25m)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(10m, 0m)).IsFalse();

      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(0.3d, 0.1d)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(0.6d, 0.2d)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(0d, 0.5d)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(-1.5d, 0.5d)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(0.35d, 0.1d)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(1e12d + 0.5d, 1d)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(1e12d, 1d)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(double.NaN, 1d)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(double.PositiveInfinity, 1d)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(1d, double.NaN)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(1d, 0d)).IsFalse();

      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(100L, 25L)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(101L, 25L)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(100L, 0L)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(long.MinValue, -1L)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(long.MinValue, 1L)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(long.MinValue, 2L)).IsTrue();
   }

   [Test]
   public async Task TemporalHelpersCoverAllDateTypesBoundariesAndLeapYears()
   {
      var clock = new TestClock(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));

      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateTimeOffset(2026, 3, 1, 11, 59, 59, TimeSpan.Zero), clock, 0)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), clock, 0)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateTimeOffset(2026, 3, 1, 12, 0, 5, TimeSpan.Zero), clock, 10)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateTime(2026, 3, 1, 11, 0, 0, DateTimeKind.Utc), clock, 0)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateTime(2026, 3, 1, 11, 0, 0, DateTimeKind.Unspecified), clock, 0)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateOnly(2026, 2, 28), clock)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInPast(new DateOnly(2026, 3, 1), clock)).IsFalse();

      await Assert.That(ValidationTemporalHelpers.IsInFuture(new DateTimeOffset(2026, 3, 1, 12, 0, 1, TimeSpan.Zero), clock, 0)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInFuture(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), clock, 0)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsInFuture(new DateTimeOffset(2026, 3, 1, 11, 59, 55, TimeSpan.Zero), clock, 10)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInFuture(new DateTime(2026, 3, 1, 13, 0, 0, DateTimeKind.Utc), clock, 0)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInFuture(new DateOnly(2026, 3, 2), clock)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsInFuture(new DateOnly(2026, 3, 1), clock)).IsFalse();

      await Assert.That(ValidationTemporalHelpers.IsWithinPast(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), clock, 60)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsWithinPast(new DateTimeOffset(2026, 3, 1, 11, 59, 0, TimeSpan.Zero), clock, 60)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsWithinPast(new DateTimeOffset(2026, 3, 1, 11, 58, 59, TimeSpan.Zero), clock, 60)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinPast(new DateTimeOffset(2026, 3, 1, 12, 0, 1, TimeSpan.Zero), clock, 60)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinPast(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), clock, -1)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinPast(new DateTime(2026, 3, 1, 11, 59, 30, DateTimeKind.Utc), clock, 60)).IsTrue();

      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), clock, 60)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(new DateTimeOffset(2026, 3, 1, 12, 1, 0, TimeSpan.Zero), clock, 60)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(new DateTimeOffset(2026, 3, 1, 12, 1, 1, TimeSpan.Zero), clock, 60)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(new DateTimeOffset(2026, 3, 1, 11, 59, 59, TimeSpan.Zero), clock, 60)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), clock, -1)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(new DateTime(2026, 3, 1, 12, 0, 30, DateTimeKind.Utc), clock, 60)).IsTrue();

      await Assert.That(ValidationTemporalHelpers.IsWithinPast(DateTimeOffset.MinValue, clock, long.MaxValue)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.IsWithinFuture(DateTimeOffset.MaxValue, clock, long.MaxValue)).IsTrue();

      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateOnly(2008, 3, 1), clock, 18)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateOnly(2008, 3, 2), clock, 18)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateOnly(2008, 2, 29), clock, 18)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateOnly(2027, 1, 1), clock, 0)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateTime(2008, 3, 1, 0, 0, 0, DateTimeKind.Utc), clock, 18)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateTimeOffset(2008, 3, 1, 0, 0, 0, TimeSpan.Zero), clock, 18)).IsTrue();

      await Assert.That(ValidationTemporalHelpers.MeetsMaxAge(new DateOnly(2008, 3, 1), clock, 18)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.MeetsMaxAge(new DateOnly(2007, 3, 1), clock, 18)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.MeetsMaxAge(new DateOnly(2027, 1, 1), clock, 100)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.MeetsMaxAge(new DateTime(2008, 3, 1, 0, 0, 0, DateTimeKind.Utc), clock, 18)).IsTrue();
      await Assert.That(ValidationTemporalHelpers.MeetsMaxAge(new DateTimeOffset(2008, 3, 1, 0, 0, 0, TimeSpan.Zero), clock, 18)).IsTrue();

      var feb28Clock = new TestClock(new DateTimeOffset(2026, 2, 28, 12, 0, 0, TimeSpan.Zero));
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateOnly(2008, 2, 29), feb28Clock, 18)).IsFalse();
      await Assert.That(ValidationTemporalHelpers.MeetsMinAge(new DateOnly(2008, 2, 29), feb28Clock, 17)).IsTrue();
   }

   [Test]
   public async Task CollectionHelpersCoverSmallLargeNullKeyAndEnumerablePaths()
   {
      int[] empty = [];
      int[] single = [1];
      int[] smallUnique = [1, 2, 3, 4, 5, 6, 7, 8];
      int[] smallDup = [1, 2, 3, 4, 5, 6, 7, 1];
      int[] largeUnique = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
      int[] largeDup = [1, 2, 3, 4, 5, 6, 7, 8, 9, 5];

      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<int>)empty)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<int>)single)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<int>)smallUnique)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<int>)smallDup)).IsFalse();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<int>)largeUnique)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<int>)largeDup)).IsFalse();

      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((IReadOnlyList<int>)new List<int>(smallUnique))).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((IReadOnlyList<int>)new List<int>(smallDup))).IsFalse();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((IReadOnlyList<int>)new List<int>(largeUnique))).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((IReadOnlyList<int>)new List<int>(largeDup))).IsFalse();

      await Assert.That(ValidationCollectionHelpers.AreItemsUnique(YieldItems(smallUnique))).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique(YieldItems(smallDup))).IsFalse();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((IEnumerable<int>)largeUnique)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((IEnumerable<int>)new List<int>(largeDup))).IsFalse();

      string[] caseItems = ["Alpha", "alpha"];
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<string>)caseItems, StringComparer.Ordinal)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreItemsUnique((ReadOnlySpan<string>)caseItems, StringComparer.OrdinalIgnoreCase)).IsFalse();

      string?[] keySmallUnique = ["a", null, "b", null, "c"];
      string?[] keySmallDup = ["a", null, "A"];
      string?[] keyLargeUnique = ["a", "b", "c", "d", "e", "f", "g", "h", null, "i"];
      string?[] keyLargeDup = ["a", "b", "c", "d", "e", "f", "g", "h", null, "A"];

      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((ReadOnlySpan<string?>)keySmallUnique, static s => s!)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((ReadOnlySpan<string?>)keySmallDup, static s => s!, StringComparer.OrdinalIgnoreCase)).IsFalse();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((ReadOnlySpan<string?>)keyLargeUnique, static s => s!, StringComparer.OrdinalIgnoreCase)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((ReadOnlySpan<string?>)keyLargeDup, static s => s!, StringComparer.OrdinalIgnoreCase)).IsFalse();

      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((IReadOnlyList<string?>)new List<string?>(keySmallUnique), static s => s!)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((IReadOnlyList<string?>)new List<string?>(keySmallDup), static s => s!, StringComparer.OrdinalIgnoreCase)).IsFalse();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((IReadOnlyList<string?>)new List<string?>(keyLargeUnique), static s => s!)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique((IReadOnlyList<string?>)new List<string?>(keyLargeDup), static s => s!, StringComparer.OrdinalIgnoreCase)).IsFalse();

      await Assert.That(ValidationCollectionHelpers.AreKeysUnique(YieldItems(keyLargeUnique), static s => s!)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.AreKeysUnique(YieldItems(keyLargeDup), static s => s!, StringComparer.OrdinalIgnoreCase)).IsFalse();

      await Assert.That(ValidationCollectionHelpers.HasAny(empty)).IsFalse();
      await Assert.That(ValidationCollectionHelpers.HasAny(single)).IsTrue();
      await Assert.That(ValidationCollectionHelpers.HasAny(YieldItems(empty))).IsFalse();
      await Assert.That(ValidationCollectionHelpers.HasAny(YieldItems(single))).IsTrue();
      await Assert.That(ValidationCollectionHelpers.HasAny(new HashSet<int> { 1 })).IsTrue();
      await Assert.That(ValidationCollectionHelpers.HasAny(new Queue<int>())).IsFalse();
      await Assert.That(ValidationCollectionHelpers.HasAny(new Queue<int>(single))).IsTrue();

      await Assert.That(ValidationCollectionHelpers.CountFast(empty)).IsEqualTo(0);
      await Assert.That(ValidationCollectionHelpers.CountFast(smallUnique)).IsEqualTo(8);
      await Assert.That(ValidationCollectionHelpers.CountFast(YieldItems(smallUnique))).IsEqualTo(8);
      await Assert.That(ValidationCollectionHelpers.CountFast(new Queue<int>(smallUnique))).IsEqualTo(8);
      await Assert.That(ValidationCollectionHelpers.CountFast(new HashSet<int>(smallUnique))).IsEqualTo(8);
   }

   [Test]
   public async Task RegexHelperReturnsMatchNoMatchAndTimeoutGracefully()
   {
      var simple = new System.Text.RegularExpressions.Regex("^[a-z]+$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromMilliseconds(200));

      var ok = ValidationRegexHelpers.SafeIsMatch(simple, "beskar".AsSpan(), out var okTimeout);
      var miss = ValidationRegexHelpers.SafeIsMatch(simple, "123".AsSpan(), out var missTimeout);

      await Assert.That(ok).IsTrue();
      await Assert.That(okTimeout).IsFalse();
      await Assert.That(miss).IsFalse();
      await Assert.That(missTimeout).IsFalse();

      var evil = new System.Text.RegularExpressions.Regex("(a+)+$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromMilliseconds(5));
      var input = new string('a', 60) + "!";
      var evilMatch = ValidationRegexHelpers.SafeIsMatch(evil, input.AsSpan(), out var timedOut);

      await Assert.That(evilMatch).IsFalse();
      await Assert.That(timedOut).IsTrue();
   }

   private static IEnumerable<T> YieldItems<T>(IEnumerable<T> source)
   {
      foreach (var item in source)
      {
         yield return item;
      }
   }
}
