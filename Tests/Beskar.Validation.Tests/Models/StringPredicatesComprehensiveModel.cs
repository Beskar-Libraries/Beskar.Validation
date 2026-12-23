using System.Net;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class StringPredicatesComprehensiveModel
{
   [Required(AllowWhitespace = true)]
   public string? WhitespaceAllowed { get; init; } = " ";

   [NotNull]
   [NotEmpty]
   public string? NonEmptyValue { get; init; } = "x";

   [NotDefault]
   public Guid NonDefaultGuid { get; init; } = Guid.Parse("550e8400-e29b-41d4-a716-446655440000");

   [ExactLength(4, Mode = StringLengthMode.Utf8Bytes)]
   public string ExactUtf8Bytes { get; init; } = "\U0001F680";

   [Length(2, 4, Mode = StringLengthMode.UnicodeRunes)]
   public string RuneRange { get; init; } = "\U0001F680\U0001F680";

   [StartsWith("PRE-", Comparison = StringComparison.Ordinal)]
   [EndsWith("-END", Comparison = StringComparison.OrdinalIgnoreCase)]
   [Contains("MID", Comparison = StringComparison.OrdinalIgnoreCase)]
   [DoesNotContain("BAD", Comparison = StringComparison.OrdinalIgnoreCase)]
   public string AffixString { get; init; } = "PRE-mid-end";

   [AllowedValues("red", "green", "blue", IgnoreCase = true)]
   public string Color { get; init; } = "RED";

   [DisallowedValues("admin", "root", IgnoreCase = true)]
   public string Username { get; init; } = "mando";

   [AllowedValues(10, 20, 30)]
   public int Tier { get; init; } = 20;

   [DisallowedValues(13, 666)]
   public int LuckyNumber { get; init; } = 7;

   [NoWhitespace]
   [Trimmed]
   [Ascii(PrintableOnly = true)]
   public string CleanToken { get; init; } = "Token123!";

   [NoControlChars(AllowTab = true, AllowNewLines = true)]
   public string MultilineText { get; init; } = "Line1\tCol2\nLine2";

   [Alpha(AllowUnicode = true)]
   public string UnicodeLetters { get; init; } = "M\u00FCller";

   [AlphaNumeric(AllowUnicode = false)]
   public string AsciiAlphaNum { get; init; } = "Code99";

   [DigitsOnly]
   public string Pin { get; init; } = "123456";

   [Parsable(typeof(IPAddress))]
   public string IpText { get; init; } = "192.0.2.1";

   [Parsable(typeof(char))]
   public string SingleCharText { get; init; } = "A";

   [Sensitive]
   [MinLength(8)]
   [ValidationName("api_secret")]
   public string ApiSecret { get; init; } = "secret-value-123";

   [SkipValidation]
   public AddressModel? SkippedNested { get; init; } = new AddressModel("", "", "ZZ");
}
