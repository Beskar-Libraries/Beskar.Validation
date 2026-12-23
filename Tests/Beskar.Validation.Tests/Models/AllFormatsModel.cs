using System.Net;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class AllFormatsModel
{
   [Url(UriConstraintKind.HttpsOnly, DisallowLocalhost = true, DisallowPrivateIp = true, DisallowUserInfo = true)]
   public string? WebhookUrl { get; set; }

   [IpAddress(IpAddressFamily.Any, DisallowLoopback = true, DisallowPrivate = true, DisallowMulticast = true)]
   public string? ClientIp { get; set; }

   [Hostname(RequireDot = true)]
   public string? Domain { get; set; }

   [PhoneNumber(RequireE164 = true)]
   public string? Phone { get; set; }

   [CreditCard(CreditCardNetwork.Visa)]
   public string? CardNumber { get; set; }

   [Iban]
   public string? BankIban { get; set; }

   [IsoCountryCode]
   public string? Country { get; set; }

   [IsoCurrencyCode]
   public string? Currency { get; set; }

   [Bcp47Language]
   public string? Locale { get; set; }

   [GuidFormat(Version = 7, DisallowEmpty = true)]
   public string? EventUuid { get; set; }

   [Base64]
   public string? PayloadBase64 { get; set; }

   [Base64Url]
   public string? TokenBase64Url { get; set; }

   [Hex(RequireEvenLength = true, AllowPrefix = true)]
   public string? DigestHex { get; set; }

   [JsonString(RequireObject = true, MaxDepth = 8)]
   public string? MetadataJson { get; set; }

   [Slug]
   public string? Handle { get; set; }

   [SemVer]
   public string? Version { get; set; }

   [Ascii(PrintableOnly = true), NoControlChars, Trimmed, NoWhitespace]
   public string? HeaderToken { get; set; }

   [Alpha]
   public string? LettersOnly { get; set; }

   [AlphaNumeric]
   public string? Code { get; set; }

   [DigitsOnly, ExactLength(6)]
   public string? Pin { get; set; }

   [StartsWith("beskar_"), EndsWith("_v1"), Contains("core"), DoesNotContain("admin")]
   public string? KeyName { get; set; }

   [Pattern(@"^[A-Z]{2}-\d{4}$", TimeoutMilliseconds = 200)]
   public string? Serial { get; set; }

   [AllowedValues("standard", "express", "overnight", IgnoreCase = true)]
   public string? Tier { get; set; }

   [DisallowedValues("root", "system", IgnoreCase = true)]
   public string? Username { get; set; }

   [Parsable(typeof(IPAddress))]
   public string? ParsableIp { get; set; }

   [Parsable(typeof(OrderId))]
   public string? ParsableOrderId { get; set; }

   [Finite]
   public double? Score { get; set; }

   [Length(1, 8, Mode = StringLengthMode.Utf8Bytes)]
   public string? Utf8Bounded { get; set; }

   [Length(1, 3, Mode = StringLengthMode.UnicodeRunes)]
   public string? RuneBounded { get; set; }
}
