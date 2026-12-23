using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class FormatAndSecurityRulesTests
{
   [Test]
   public async Task ValidFormatsModelPassesEveryBuiltInValidator()
   {
      var valid = CreateValidFormats();

      using var result = valid.Validate();

      await Assert.That(result.IsValid).IsTrue();
      await Assert.That(result.Count).IsEqualTo(0);
   }

   [Test]
   public async Task SsrfAndInjectionDefensesRejectHostileInputs()
   {
      var hostileLocalhost = new AllFormatsModel { WebhookUrl = "https://localhost/hook" };
      await Assert.That(hostileLocalhost.IsValid()).IsFalse();

      var hostileHttp = new AllFormatsModel { WebhookUrl = "http://api.example.com/hook" };
      await Assert.That(hostileHttp.IsValid()).IsFalse();

      var hostilePrivate = new AllFormatsModel { WebhookUrl = "https://10.0.0.5/internal" };
      await Assert.That(hostilePrivate.IsValid()).IsFalse();

      var hostileUserInfo = new AllFormatsModel { WebhookUrl = "https://user:pass@api.example.com/hook" };
      await Assert.That(hostileUserInfo.IsValid()).IsFalse();

      var hostileMappedLoopback = new AllFormatsModel { ClientIp = "::ffff:127.0.0.1" };
      await Assert.That(hostileMappedLoopback.IsValid()).IsFalse();

      var hostileCrlf = new AllFormatsModel { HeaderToken = "valid\r\nX-Injected: 1" };
      await Assert.That(hostileCrlf.IsValid()).IsFalse();

      var hostileNan = new AllFormatsModel { Score = double.NaN };
      await Assert.That(hostileNan.IsValid()).IsFalse();

      var hostileInf = new AllFormatsModel { Score = double.PositiveInfinity };
      await Assert.That(hostileInf.IsValid()).IsFalse();

      var hostileIpv6Loopback = new AllFormatsModel { WebhookUrl = "https://[::1]/hook" };
      await Assert.That(hostileIpv6Loopback.IsValid()).IsFalse();

      var hostileIpv6MappedPrivate = new AllFormatsModel { WebhookUrl = "https://[::ffff:10.0.0.1]/hook" };
      await Assert.That(hostileIpv6MappedPrivate.IsValid()).IsFalse();

      var hostileMetadata = new AllFormatsModel { WebhookUrl = "https://169.254.169.254/latest/meta-data/" };
      await Assert.That(hostileMetadata.IsValid()).IsFalse();

      var hostileIpv6Any = new AllFormatsModel { WebhookUrl = "https://[::]/hook" };
      await Assert.That(hostileIpv6Any.IsValid()).IsFalse();
   }

   [Test]
   public async Task PrecisionScaleAndJsonTrailingTokensEnforceStrictBounds()
   {
      await Assert.That(Helpers.ValidationFinancialHelpers.HasValidPrecisionScale(99999.99m, 7, 2, false)).IsTrue();
      await Assert.That(Helpers.ValidationFinancialHelpers.HasValidPrecisionScale(123456m, 7, 2, false)).IsFalse();
      await Assert.That(Helpers.ValidationFinancialHelpers.HasValidPrecisionScale(0.123m, 7, 2, false)).IsFalse();
      await Assert.That(Helpers.ValidationFinancialHelpers.HasValidPrecisionScale(12.300m, 7, 2, true)).IsTrue();
      await Assert.That(Helpers.ValidationFinancialHelpers.HasValidPrecisionScale(12.300m, 7, 2, false)).IsFalse();

      await Assert.That(Helpers.ValidationStringHelpers.IsValidJson("{\"a\":1}  ".AsSpan(), true, 8)).IsTrue();
      await Assert.That(Helpers.ValidationStringHelpers.IsValidJson("{\"a\":1} {}".AsSpan(), true, 8)).IsFalse();
      await Assert.That(Helpers.ValidationStringHelpers.IsValidJson("{\"a\":1} garbage".AsSpan(), true, 8)).IsFalse();
   }

   [Test]
   public async Task SensitiveAndCreditCardFieldsAlwaysRedactAttemptedValues()
   {
      var badCard = new AllFormatsModel { CardNumber = "4111-1111-1111-1112" };
      var opts = new ValidationOptions { IncludeAttemptedValues = true };

      using var result = badCard.Validate(in opts);

      await Assert.That(result.Count).IsEqualTo(1);
      await Assert.That(result.FirstError.Code).IsEqualTo(ValidationErrorCodes.CreditCard);
      await Assert.That(result.FirstError.AttemptedValue).IsEqualTo("[REDACTED]");
   }

   [Test]
   public async Task Utf8BytesAndUnicodeRunesLengthModesMeasureAccurately()
   {
      var valid = new AllFormatsModel
      {
         Utf8Bounded = "ab\u00E9\u00E9",
         RuneBounded = "\U0001F680\U0001F525\u2764"
      };
      await Assert.That(valid.IsValid()).IsTrue();

      var tooManyBytes = new AllFormatsModel { Utf8Bounded = "\U0001F680\U0001F680\U0001F680" };
      using var bytesResult = tooManyBytes.Validate();
      await Assert.That(bytesResult.FirstError.PropertyPath).IsEqualTo("Utf8Bounded");
      await Assert.That(bytesResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.Length);

      var tooManyRunes = new AllFormatsModel { RuneBounded = "\U0001F680\U0001F525\u2764\u2605" };
      using var runesResult = tooManyRunes.Validate();
      await Assert.That(runesResult.FirstError.PropertyPath).IsEqualTo("RuneBounded");
      await Assert.That(runesResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.Length);
   }

   [Test]
   public async Task InvalidFormatValuesEmitExactCanonicalErrorCodes()
   {
      var model = new AllFormatsModel
      {
         Domain = "-bad..host",
         Phone = "555-1234",
         BankIban = "DE89370400440532013001",
         Country = "us",
         Currency = "US1",
         Locale = "123",
         EventUuid = Guid.NewGuid().ToString(),
         PayloadBase64 = "not!base64",
         TokenBase64Url = "bad+slash/",
         DigestHex = "0x123",
         MetadataJson = "[1,2,3]",
         Handle = "Bad--Slug-",
         Version = "01.2.3",
         LettersOnly = "abc123",
         Code = "abc_123",
         Pin = "12a456",
         KeyName = "bad_admin_key",
         Serial = "A-12",
         Tier = "teleport",
         Username = "ROOT",
         ParsableIp = "999.999.999.999",
         ParsableOrderId = "not-a-guid"
      };

      using var result = model.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Hostname)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.PhoneNumber)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Iban)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.IsoCountryCode)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.IsoCurrencyCode)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Bcp47Language)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.GuidFormat)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Base64)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Base64Url)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Hex)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.JsonString)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Slug)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.SemVer)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Alpha)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.AlphaNumeric)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.DigitsOnly)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Pattern)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.AllowedValues)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.DisallowedValues)).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.Parsable)).IsTrue();
   }

   private static AllFormatsModel CreateValidFormats()
      => new()
      {
         WebhookUrl = "https://hooks.beskar.dev/events",
         ClientIp = "8.8.8.8",
         Domain = "api.beskar.dev",
         Phone = "+15551234567",
         CardNumber = "4111-1111-1111-1111",
         BankIban = "DE89 3704 0044 0532 0130 00",
         Country = "DE",
         Currency = "EUR",
         Locale = "en-US",
         EventUuid = Guid.CreateVersion7().ToString(),
         PayloadBase64 = "SGVsbG8=",
         TokenBase64Url = "SGVsbG8td29ybGRfMQ",
         DigestHex = "0xdeadBEEF",
         MetadataJson = "{\"ok\":true,\"n\":1}",
         Handle = "beskar-validation-11",
         Version = "11.0.0-rc.1+build.42",
         HeaderToken = "tok_ABC123",
         LettersOnly = "Beskar",
         Code = "Beskar11",
         Pin = "042789",
         KeyName = "beskar_core_v1",
         Serial = "BK-2026",
         Tier = "Express",
         Username = "mando",
         ParsableIp = "2001:4860:4860::8888",
         ParsableOrderId = Guid.NewGuid().ToString(),
         Score = 99.5,
         Utf8Bounded = "beskar",
         RuneBounded = "abc"
      };

   private static bool HasCode(ReadOnlySpan<ValidationError> errors, string code)
   {
      for (var i = 0; i < errors.Length; i++)
      {
         if (errors[i].Code == code)
         {
            return true;
         }
      }

      return false;
   }
}
