using System.Text.Json;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Generated;
using Beskar.Validation.Options;
using Beskar.Validation.Tests.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Beskar.Validation.Tests;

public sealed class AttributeRulesComprehensiveTests
{
   [Test]
   public async Task NumericBoundsModelValidatesCleanlyWhenAllBoundariesSatisfied()
   {
      var model = new NumericBoundsComprehensiveModel();
      using var result = model.Validate();

      await Assert.That(result.IsValid).IsTrue();
      await Assert.That(model.IsValid()).IsTrue();
   }

   [Test]
   [Arguments(9, false)]
   [Arguments(10, true)]
   [Arguments(100, true)]
   [Arguments(101, false)]
   public async Task NumericMinMaxBoundariesBehaveInclusively(int value, bool expectedValid)
   {
      var model = new NumericBoundsComprehensiveModel { IntMinMax = value };
      await Assert.That(model.IsValid()).IsEqualTo(expectedValid);
   }

   [Test]
   [Arguments(1, false)]
   [Arguments(2, true)]
   [Arguments(9, true)]
   [Arguments(10, false)]
   public async Task NumericExclusiveRangeRejectsEndpoints(int value, bool expectedValid)
   {
      var model = new NumericBoundsComprehensiveModel { ExclusiveIntRange = value };
      await Assert.That(model.IsValid()).IsEqualTo(expectedValid);
   }

   [Test]
   [Arguments(0, false)]
   [Arguments(1, true)]
   [Arguments(999, true)]
   [Arguments(1000, false)]
   public async Task NumericGreaterThanAndLessThanRejectExactBounds(long value, bool expectedValid)
   {
      var model = new NumericBoundsComprehensiveModel { LongOpenBounds = value };
      await Assert.That(model.IsValid()).IsEqualTo(expectedValid);
   }

   [Test]
   public async Task NumericSignFiniteMultipleAndScaleAttributesEnforceAllEdgeCases()
   {
      await Assert.That(new NumericBoundsComprehensiveModel { PositiveVal = 0 }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { NegativeVal = 0 }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { NonNegativeVal = -1 }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { NonPositiveVal = 1 }.IsValid()).IsFalse();

      await Assert.That(new NumericBoundsComprehensiveModel { BoundedDouble = double.NaN }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { BoundedDouble = double.PositiveInfinity }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { BoundedDouble = double.NegativeInfinity }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { BoundedDouble = 0.0 }.IsValid()).IsTrue();
      await Assert.That(new NumericBoundsComprehensiveModel { BoundedDouble = 1.0 }.IsValid()).IsTrue();

      await Assert.That(new NumericBoundsComprehensiveModel { FiniteFloat = float.NaN }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { FiniteFloat = float.PositiveInfinity }.IsValid()).IsFalse();

      await Assert.That(new NumericBoundsComprehensiveModel { QuarterStepDecimal = 1.30m }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { MultipleOfFiveLong = 26 }.IsValid()).IsFalse();

      await Assert.That(new NumericBoundsComprehensiveModel { StrictScaleDecimal = 12.340m }.IsValid()).IsFalse();
      await Assert.That(new NumericBoundsComprehensiveModel { RelaxedScaleDecimal = 12.3400m }.IsValid()).IsTrue();
      await Assert.That(new NumericBoundsComprehensiveModel { RelaxedScaleDecimal = 12.345m }.IsValid()).IsFalse();
   }

   [Test]
   public async Task StringPredicatesModelValidatesAllRulesAndSensitiveRedaction()
   {
      var valid = new StringPredicatesComprehensiveModel();
      using var okResult = valid.Validate();
      await Assert.That(okResult.IsValid).IsTrue();

      await Assert.That(new StringPredicatesComprehensiveModel { WhitespaceAllowed = "" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { WhitespaceAllowed = null }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { NonEmptyValue = null }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { NonEmptyValue = "" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { NonDefaultGuid = Guid.Empty }.IsValid()).IsFalse();

      await Assert.That(new StringPredicatesComprehensiveModel { ExactUtf8Bytes = "abc" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { ExactUtf8Bytes = "abcd" }.IsValid()).IsTrue();
      await Assert.That(new StringPredicatesComprehensiveModel { RuneRange = "\U0001F680" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { RuneRange = "\U0001F680\U0001F680\U0001F680\U0001F680\U0001F680" }.IsValid()).IsFalse();

      await Assert.That(new StringPredicatesComprehensiveModel { AffixString = "pre-mid-end" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { AffixString = "PRE-mid-stop" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { AffixString = "PRE-none-END" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { AffixString = "PRE-mid-bad-END" }.IsValid()).IsFalse();

      await Assert.That(new StringPredicatesComprehensiveModel { Color = "yellow" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { Username = "ADMIN" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { Tier = 25 }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { LuckyNumber = 666 }.IsValid()).IsFalse();

      await Assert.That(new StringPredicatesComprehensiveModel { CleanToken = "a b" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { CleanToken = "abc\u00E9" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { MultilineText = "bad\0text" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { UnicodeLetters = "M\u00FCller1" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { AsciiAlphaNum = "M\u00FCller" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { Pin = "123a" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { IpText = "not-an-ip" }.IsValid()).IsFalse();
      await Assert.That(new StringPredicatesComprehensiveModel { SingleCharText = "AB" }.IsValid()).IsFalse();

      var secretFail = new StringPredicatesComprehensiveModel { ApiSecret = "short" };
      using var secretRes = secretFail.Validate(new ValidationOptions { IncludeAttemptedValues = true });
      await Assert.That(secretRes.IsInvalid).IsTrue();
      await Assert.That(secretRes.FirstError.PropertyPath).IsEqualTo("api_secret");
      await Assert.That(secretRes.FirstError.AttemptedValue).IsEqualTo("[REDACTED]");
   }

   [Test]
   public async Task CrossFieldConditionsAndAllThreeCustomRuleSignaturesWork()
   {
      var valid = new CrossFieldAndCustomComprehensiveModel();
      using var okResult = valid.Validate();
      await Assert.That(okResult.IsValid).IsTrue();

      await Assert.That(new CrossFieldAndCustomComprehensiveModel { Email = null, Phone = null }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { Email = null, Phone = "+14155552671" }.IsValid()).IsTrue();

      await Assert.That(new CrossFieldAndCustomComprehensiveModel { CouponCode = "SAVE10", PartnerCode = "P1" }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { CouponCode = "SAVE10", PartnerCode = null }.IsValid()).IsTrue();

      await Assert.That(new CrossFieldAndCustomComprehensiveModel { CardToken = "tok_1", CardLast4 = null }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { CardToken = "tok_1", CardLast4 = "4242" }.IsValid()).IsTrue();

      await Assert.That(new CrossFieldAndCustomComprehensiveModel { StrictMax = 10 }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { InclusiveMax = 9 }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { StrictUnder = 20 }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { InclusiveUnder = 21 }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { ConfirmPassword = "mismatch" }.IsValid()).IsFalse();
      await Assert.That(new CrossFieldAndCustomComprehensiveModel { OldPassword = "secret123" }.IsValid()).IsFalse();

      var entMissing = new CrossFieldAndCustomComprehensiveModel { IsEnterprise = true, PersonalPlan = null };
      await Assert.That(entMissing.IsValid()).IsFalse();

      var entProhibited = new CrossFieldAndCustomComprehensiveModel { IsEnterprise = true, CompanyName = "Beskar", FreeTrialCode = "FREE" };
      await Assert.That(entProhibited.IsValid()).IsFalse();

      var entValid = new CrossFieldAndCustomComprehensiveModel { IsEnterprise = true, CompanyName = "Beskar", PersonalPlan = null };
      await Assert.That(entValid.IsValid()).IsTrue();

      var personalMissing = new CrossFieldAndCustomComprehensiveModel { IsEnterprise = false, PersonalPlan = null };
      await Assert.That(personalMissing.IsValid()).IsFalse();

      var fieldWhen = new CrossFieldAndCustomComprehensiveModel { RequireReason = true, Reason = null };
      await Assert.That(fieldWhen.IsValid()).IsFalse();

      var methodUnless = new CrossFieldAndCustomComprehensiveModel { SkipAliasFlag = false, Alias = "ab" };
      await Assert.That(methodUnless.IsValid()).IsFalse();

      using var ctxCustom = new CrossFieldAndCustomComprehensiveModel { CustomTag = "CTX-FAIL" }.Validate();
      await Assert.That(ctxCustom.FirstError.Code).IsEqualTo("custom.ctx");

      using var paramlessCustom = new CrossFieldAndCustomComprehensiveModel { CustomTag = "PARAMLESS-FAIL" }.Validate();
      await Assert.That(paramlessCustom.FirstError.Code).IsEqualTo("custom.paramless");

      using var valueCustom = new CrossFieldAndCustomComprehensiveModel { CustomTag = "VALUE-FAIL" }.Validate();
      await Assert.That(valueCustom.FirstError.Code).IsEqualTo("custom.value");
   }

   [Test]
   public async Task ValidationRunnerCoversNullInstanceTryValidateAndMemoryResults()
   {
      NumericBoundsComprehensiveModel? nullModel = null;

      using var nullRes = ValidationRunner.Validate(in nullModel!);
      await Assert.That(nullRes.IsInvalid).IsTrue();
      await Assert.That(nullRes.FirstError.Code).IsEqualTo(ValidationErrorCodes.NullInstance);
      await Assert.That(ValidationRunner.IsValid(in nullModel!)).IsFalse();

      var validModel = new NumericBoundsComprehensiveModel();
      var invalidModel = new NumericBoundsComprehensiveModel { PositiveVal = -5 };

      await Assert.That(ValidationRunner.TryValidate(in validModel, out var okFailure)).IsTrue();
      await Assert.That(okFailure).IsNull();

      await Assert.That(ValidationRunner.TryValidate(in invalidModel, out var badFailure)).IsFalse();
      await Assert.That(badFailure).IsNotNull();
      await Assert.That(badFailure!.Count).IsEqualTo(1);

      var okRes = ValidationRunner.ValidateToResult(validModel);
      var badRes = ValidationRunner.ValidateToResult(invalidModel);
      await Assert.That(okRes.IsSuccess).IsTrue();
      await Assert.That(badRes.IsSuccess).IsFalse();

      var okVoid = ValidationRunner.ValidateToVoidResult(in validModel);
      var badVoid = ValidationRunner.ValidateToVoidResult(in invalidModel);
      await Assert.That(okVoid.IsSuccess).IsTrue();
      await Assert.That(badVoid.IsSuccess).IsFalse();
   }

   [Test]
   public async Task DiNamedOptionsConfigureDefaultsAndServiceProviderExtensionsWork()
   {
      var clock = new TestClock(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
      var services = new ServiceCollection();
      services.AddSingleton<TimeProvider>(clock);

      services
         .AddBeskarValidation()
         .ConfigureDefaults(new ValidationOptions { TreatWarningsAsErrors = true, MaxErrors = 5 })
         .UseLocalizer<GenericDiLocalizer>()
         .UseObserver<GenericDiObserver>()
         .AddGeneratedValidators();

      services.AddOptions<AppConfigOptions>("Primary")
         .Configure(static o =>
         {
            o.ApiBaseUrl = "https://api.beskar.dev";
            o.MaxConcurrency = 32;
            o.RequestTimeout = TimeSpan.FromSeconds(30);
         })
         .ValidateBeskar();

      services.AddOptions<AppConfigOptions>("Invalid")
         .Configure(static o =>
         {
            o.ApiBaseUrl = "http://localhost";
            o.MaxConcurrency = 0;
            o.RequestTimeout = TimeSpan.FromHours(1);
         })
         .ValidateBeskar();

      await using var provider = services.BuildServiceProvider();

      var defaults = provider.GetBeskarValidationDefaults();
      await Assert.That(defaults.TreatWarningsAsErrors).IsTrue();
      await Assert.That(defaults.MaxErrors).IsEqualTo(5);
      await Assert.That(defaults.TimeProvider).IsEqualTo(clock);

      var monitor = provider.GetRequiredService<IOptionsMonitor<AppConfigOptions>>();
      var primary = monitor.Get("Primary");
      await Assert.That(primary.MaxConcurrency).IsEqualTo(32);

      Assert.Throws<OptionsValidationException>(() => _ = monitor.Get("Invalid"));

      var validator = provider.GetRequiredService<IValidator<MixedSeverityOptionsModel>>();
      var warnModel = new MixedSeverityOptionsModel { Count = 5, Note = null };
      using var warnRes = validator.Validate(in warnModel);
      await Assert.That(warnRes.IsInvalid).IsTrue();
   }

   [Test]
   public async Task PatchAndOptionalJsonConvertersRoundTripAllThreeStates()
   {
      var jsonOptions = new JsonSerializerOptions
      {
         PropertyNamingPolicy = JsonNamingPolicy.CamelCase
      };
      jsonOptions.AddGeneratedValidationJsonConverters();
      var typeInfo = new PatchCustomerJsonContext(jsonOptions).PatchCustomerRequest;

      var serialized = JsonSerializer.Serialize(
         new PatchCustomerRequest
         {
            DisplayName = Patch<string>.Of("Mando"),
            BackupEmail = Patch<string?>.Null(),
            Age = Patch<int>.Omitted,
            Tag = Optional<string?>.Null(),
            Nickname = Optional<string?>.Of("Din")
         },
         typeInfo);

      var roundTripped = JsonSerializer.Deserialize(serialized, typeInfo);
      await Assert.That(roundTripped).IsNotNull();
      await Assert.That(roundTripped!.DisplayName).IsEqualTo(Patch<string>.Of("Mando"));
      await Assert.That(roundTripped.BackupEmail.IsNull).IsTrue();
      await Assert.That(roundTripped.Age.IsNull).IsTrue();
      await Assert.That(roundTripped.Tag.IsNull).IsTrue();
      await Assert.That(roundTripped.Nickname).IsEqualTo(Optional<string?>.Of("Din"));

      var omittedOnly = JsonSerializer.Deserialize("{}", typeInfo);
      await Assert.That(omittedOnly!.DisplayName.IsOmitted).IsTrue();
      await Assert.That(omittedOnly.BackupEmail.IsOmitted).IsTrue();
      await Assert.That(omittedOnly.Tag.IsOmitted).IsTrue();
      await Assert.That(omittedOnly.Nickname.IsOmitted).IsTrue();
   }
}
