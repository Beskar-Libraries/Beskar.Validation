using System.Buffers;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Generated;
using Beskar.Validation.Helpers;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class DeepEdgeAndRedTeamTests
{
   [Test]
   public async Task DictionaryItemScalarRulesValidateValuesAndEmitKeyedPaths()
   {
      var valid = new DictionaryItemRulesModel
      {
         Labels = new Dictionary<string, string> { ["env"] = "prod", ["tier"] = "gold" },
         Contacts = new Dictionary<string, string> { ["primary"] = "ops@beskar.dev" },
         Scores = new Dictionary<string, int> { ["cpu"] = 45, ["mem"] = 80 }
      };

      await Assert.That(valid.IsValid()).IsTrue();

      var invalid = new DictionaryItemRulesModel
      {
         Labels = new Dictionary<string, string> { ["ok"] = "prod", ["bad"] = " " },
         Contacts = new Dictionary<string, string> { ["ops"] = "not-an-email" },
         Scores = new Dictionary<string, int> { ["cpu"] = 101 }
      };

      using var result = invalid.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.Count).IsEqualTo(4);

      var paths = new HashSet<string>(StringComparer.Ordinal);

      for (var i = 0; i < result.Errors.Length; i++)
      {
         paths.Add(result.Errors[i].PropertyPath);
      }

      await Assert.That(paths.Contains("Labels[bad]")).IsTrue();
      await Assert.That(paths.Contains("Contacts[ops]")).IsTrue();
      await Assert.That(paths.Contains("Scores[cpu]")).IsTrue();
   }

   [Test]
   public async Task KeywordEscapedIdentifiersCompileAndEmitUnescapedPaths()
   {
      var valid = new KeywordIdentifiersModel
      {
         @default = "alpha",
         @class = "alpha",
         @event = "order.created"
      };

      await Assert.That(valid.IsValid()).IsTrue();

      var invalid = new KeywordIdentifiersModel
      {
         @default = "alpha",
         @class = "beta",
         @event = "a",
         @params = "b"
      };

      using var result = invalid.Validate();

      await Assert.That(result.Count).IsEqualTo(2);
      await Assert.That(result.Errors[0].PropertyPath).IsEqualTo("default");
      await Assert.That(result.Errors[0].Code).IsEqualTo(ValidationErrorCodes.EqualToProperty);
      await Assert.That(result.Errors[1].Code).IsEqualTo(ValidationErrorCodes.MutuallyExclusive);
   }

   [Test]
   public async Task RegexNonBacktrackingRunsInLinearTimeAndBacktrackingTimesOutSafely()
   {
      var evilInput = new string('a', 34) + "X";

      var linear = new RegexHardeningModel { LinearPattern = evilInput };
      using var linearResult = linear.Validate();

      await Assert.That(linearResult.IsInvalid).IsTrue();
      await Assert.That(linearResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.Pattern);

      var backtracking = new RegexHardeningModel { BacktrackingPattern = evilInput };
      using var btResult = backtracking.Validate();

      await Assert.That(btResult.IsInvalid).IsTrue();
      await Assert.That(btResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.PatternTimeout);
   }

   [Test]
   public async Task UrlBlocksBackslashParserDifferentialsAndFullwidthUnicodeLocalhost()
   {
      string[] adversarialUrls =
      [
         "https://localhost\\@example.com/hook",
         "https://127.0.0.1\\foo.example.com/hook",
         "https://example.com\\path",
         "https://localhost\u3002/hook",
         "https://\uFF4C\uFF4F\uFF43\uFF41\uFF4C\uFF48\uFF4F\uFF53\uFF54/hook",
         "https://127\u30020\u30020\u30021/hook",
         "https://[::ffff:7f00:1]/hook",
         "https://[0000:0000:0000:0000:0000:0000:0000:0001]/hook",
         "https://example.com:99999/hook",
         "https://example.com\r\nX-Injected: 1"
      ];

      for (var i = 0; i < adversarialUrls.Length; i++)
      {
         var ok = ValidationNetworkHelpers.IsValidUrl(
            adversarialUrls[i],
            UriConstraintKind.HttpsOnly,
            disallowLocalhost: true,
            disallowPrivateIp: true,
            disallowUserInfo: true);

         await Assert.That(ok).IsFalse();
      }
   }

   [Test]
   public async Task SeverityFilteringPromotesWarningsWithoutLeakingInfoAndFirstErrorPrefersBlocking()
   {
      var warningAndInfoOnly = new SeverityOrderModel
      {
         InfoFirst = "short",
         WarningSecond = "hi",
         ErrorThird = "present"
      };

      var promoOpts = new ValidationOptions { TreatWarningsAsErrors = true };
      using var promoResult = warningAndInfoOnly.Validate(in promoOpts);

      await Assert.That(promoResult.IsInvalid).IsTrue();
      await Assert.That(promoResult.FirstError.PropertyPath).IsEqualTo("WarningSecond");
      await Assert.That(promoResult.FirstError.Severity).IsEqualTo(ValidationSeverity.Warning);

      var problem = promoResult.ToProblemDetails();
      await Assert.That(problem.Errors.ContainsKey("WarningSecond")).IsTrue();
      await Assert.That(problem.Errors.ContainsKey("InfoFirst")).IsFalse();
      await Assert.That(problem.Violations!.Length).IsEqualTo(1);

      var noViolations = promoResult.ToProblemDetails(new ValidationProblemOptions { IncludeViolations = false });
      await Assert.That(noViolations.Violations).IsNull();

      var withInfo = promoResult.ToProblemDetails(new ValidationProblemOptions { IncludeNonErrors = true });
      await Assert.That(withInfo.Errors.ContainsKey("InfoFirst")).IsTrue();
      await Assert.That(withInfo.Errors.ContainsKey("WarningSecond")).IsTrue();

      var buf = new ArrayBufferWriter<byte>(256);
      promoResult.WriteProblemDetailsJson(buf);
      var json = Encoding.UTF8.GetString(buf.WrittenSpan);
      using var doc = JsonDocument.Parse(json);

      await Assert.That(doc.RootElement.GetProperty("errors").TryGetProperty("WarningSecond", out _)).IsTrue();
      await Assert.That(doc.RootElement.GetProperty("errors").TryGetProperty("InfoFirst", out _)).IsFalse();

      var allThree = new SeverityOrderModel
      {
         InfoFirst = "short",
         WarningSecond = "hi",
         ErrorThird = ""
      };

      using var allResult = allThree.Validate();
      await Assert.That(allResult.FirstError.PropertyPath).IsEqualTo("ErrorThird");
      await Assert.That(allResult.FirstError.Severity).IsEqualTo(ValidationSeverity.Error);
      await Assert.That(allResult.ToFailure().FirstError.PropertyPath).IsEqualTo("ErrorThird");
   }

   [Test]
   public async Task PathStackOverflowBeyondSixteenSegmentsMaterializesAndPopsCleanly()
   {
      var deepest = new RecursiveNodeModel { Name = "" };
      var current = deepest;

      for (var i = 0; i < 20; i++)
      {
         current = new RecursiveNodeModel { Name = "ok", Child = current };
      }

      using var result = current.Validate(new ValidationOptions { MaxDepth = 30 });

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.Count).IsEqualTo(1);
      await Assert.That(result.FirstError.Code).IsEqualTo(ValidationErrorCodes.Required);

      var expectedPrefix = string.Join(".", Enumerable.Repeat("Child", 20)) + ".Name";
      await Assert.That(result.FirstError.PropertyPath).IsEqualTo(expectedPrefix);
   }

   [Test]
   public async Task PatchAndOptionalFullTriStateApiBehavesDeterministically()
   {
      var omitted = Patch<string>.Omitted;
      var explicitNull = Patch<string>.Null();
      Patch<string> value = "beskar";

      await Assert.That(omitted.IsOmitted).IsTrue();
      await Assert.That(omitted.IsSpecified).IsFalse();
      await Assert.That(omitted.TryGetValue(out _)).IsFalse();
      await Assert.That(omitted.ToString()).IsEqualTo("Omitted");
      await Assert.That(explicitNull.IsNull).IsTrue();
      await Assert.That(explicitNull.IsSpecified).IsTrue();
      await Assert.That(explicitNull.ToString()).IsEqualTo("Null");
      await Assert.That(value.HasValue).IsTrue();
      await Assert.That(value.TryGetValue(out var extracted)).IsTrue();
      await Assert.That(extracted).IsEqualTo("beskar");

      string? target = "initial";
      await Assert.That(omitted.TryApply(ref target)).IsFalse();
      await Assert.That(target).IsEqualTo("initial");
      await Assert.That(explicitNull.TryApply(ref target)).IsTrue();
      await Assert.That(target).IsNull();
      await Assert.That(value.TryApply(ref target)).IsTrue();
      await Assert.That(target).IsEqualTo("beskar");

      var appliedCount = 0;
      omitted.ApplyTo(_ => appliedCount++);
      value.ApplyIfHasValue(_ => appliedCount++);
      explicitNull.ApplyIfHasValue(_ => appliedCount++);
      await Assert.That(appliedCount).IsEqualTo(1);

      var mappedLen = value.Map(static s => s.Length);
      await Assert.That(mappedLen.Value).IsEqualTo(6);
      await Assert.That(omitted.Map(static s => s.Length).IsOmitted).IsTrue();
      await Assert.That(explicitNull.Map(static s => s.Length).IsNull).IsTrue();

      var opt = value.ToOptional();
      await Assert.That(opt.GetValueOrDefault("fallback")).IsEqualTo("beskar");
      await Assert.That(Optional<string>.Omitted.GetValueOrDefault("fallback")).IsEqualTo("fallback");
      await Assert.That(opt.ToPatch() == value).IsTrue();
      await Assert.That(opt != Optional<string>.Null()).IsTrue();
      await Assert.That(opt.GetHashCode()).IsEqualTo(Optional<string>.Of("beskar").GetHashCode());

      var threw = false;

      try
      {
         _ = omitted.Value;
      }
      catch (InvalidOperationException)
      {
         threw = true;
      }

      await Assert.That(threw).IsTrue();
   }

   [Test]
   public async Task CustomValidationErrorPoolIsolatesRentalsAndRecyclesToOwningPool()
   {
      var customPool = new ValidationErrorPool(maxSize: 2, initialSize: 1);
      var buf1 = customPool.Rent(out var ver1);
      await Assert.That(customPool.Return(buf1, ver1)).IsTrue();
      await Assert.That(customPool.Return(buf1, ver1)).IsFalse();

      var buf2 = customPool.Rent(out var ver2);
      await Assert.That(ReferenceEquals(buf1, buf2)).IsTrue();
      await Assert.That(ver2).IsNotEqualTo(ver1);

      await Assert.That(customPool.Return(buf2, ver2)).IsTrue();
   }

   [Test]
   public async Task DerivedOverrideMergesNonValidatedBaseAttributesAndSkipsInaccessibleAndExplicitInterfaceMembers()
   {
      var empty = new DerivedOverrideValidatedModel { Name = "" };
      using var emptyRes = empty.Validate();

      await Assert.That(emptyRes.IsInvalid).IsTrue();
      await Assert.That(emptyRes.Count).IsEqualTo(2);
      await Assert.That(emptyRes.Errors[0].Code).IsEqualTo(ValidationErrorCodes.Required);
      await Assert.That(emptyRes.Errors[1].Code).IsEqualTo(ValidationErrorCodes.MinLength);

      var tooShort = new DerivedOverrideValidatedModel { Name = "ab" };
      using var shortRes = tooShort.Validate();

      await Assert.That(shortRes.Count).IsEqualTo(1);
      await Assert.That(shortRes.FirstError.Code).IsEqualTo(ValidationErrorCodes.MinLength);

      var valid = new DerivedOverrideValidatedModel { Name = "Mandalore" };
      await Assert.That(valid.IsValid()).IsTrue();
      await Assert.That(valid.ReadHiddenStreet().Length).IsGreaterThan(0);
   }

   [Test]
   public async Task PhoneCreditCardIbanAndGuidRejectJunkPaddingUnbalancedParensAndWhitespace()
   {
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber("+1 (555) 123-4567", requireE164: false)).IsTrue();
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber("((555) 123-4567", requireE164: false)).IsFalse();
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber("555) 123-4567", requireE164: false)).IsFalse();
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber("() 555-123-4567", requireE164: false)).IsFalse();
      await Assert.That(ValidationNetworkHelpers.IsValidPhoneNumber(new string('-', 100) + "1234567", requireE164: false)).IsFalse();

      await Assert.That(ValidationFinancialHelpers.IsValidCreditCard("-4111-1111-1111-1111", CreditCardNetwork.Visa, allowSeparators: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidCreditCard("4111-1111-1111-1111-", CreditCardNetwork.Visa, allowSeparators: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidCreditCard(new string('-', 50) + "4111111111111111", CreditCardNetwork.Visa, allowSeparators: true)).IsFalse();

      await Assert.That(ValidationFinancialHelpers.IsValidIban(" DE89370400440532013000", allowSpaces: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidIban("DE89370400440532013000 ", allowSpaces: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidIban(new string(' ', 80) + "DE89370400440532013000", allowSpaces: true)).IsFalse();
      await Assert.That(ValidationFinancialHelpers.IsValidIban("BR1800000000141455123924100C2", allowSpaces: true)).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsValidIban("BR1800000000141455123924100C", allowSpaces: true)).IsFalse();

      var validGuid = Guid.NewGuid().ToString();
      await Assert.That(ValidationStringHelpers.IsValidGuid(validGuid, requiredVersion: 0, disallowEmpty: true)).IsTrue();
      await Assert.That(ValidationStringHelpers.IsValidGuid(" " + validGuid, requiredVersion: 0, disallowEmpty: true)).IsFalse();
      await Assert.That(ValidationStringHelpers.IsValidGuid(validGuid + " ", requiredVersion: 0, disallowEmpty: true)).IsFalse();
   }

   [Test]
   public async Task GeneratedJsonConverterRegistrationDeduplicatesTypeSafeIdConverters()
   {
      var options = new JsonSerializerOptions();
      options.AddGeneratedValidationJsonConverters();

      var orderIdConverterCount = 0;

      for (var i = 0; i < options.Converters.Count; i++)
      {
         var name = options.Converters[i].GetType().FullName ?? string.Empty;

         if (name.Contains("TypeSafeIdJsonConverter", StringComparison.Ordinal)
            && name.Contains("OrderId", StringComparison.Ordinal))
         {
            orderIdConverterCount++;
         }
      }

      await Assert.That(orderIdConverterCount).IsEqualTo(1);
   }
}
