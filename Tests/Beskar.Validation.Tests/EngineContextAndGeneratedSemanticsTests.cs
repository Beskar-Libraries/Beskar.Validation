using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Localization;
using Beskar.Validation.Tests.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Tests;

public sealed class EngineContextAndGeneratedSemanticsTests
{
   [Test]
   public async Task PerCallOptionsCanDisableAttemptedValuesAndWarningPromotionOverDiDefaults()
   {
      var services = new ServiceCollection();
      services
         .AddBeskarValidation(new ValidationOptions
         {
            IncludeAttemptedValues = true,
            TreatWarningsAsErrors = true
         })
         .AddValidator<AddressModel>()
         .AddValidator<RuleSetAndWarningModel>();

      await using var provider = services.BuildServiceProvider();

      var addressValidator = provider.GetRequiredService<IValidator<AddressModel>>();
      using var redactedResult = addressValidator.Validate(
         new AddressModel("100 Forge Way", "XX", "90210"),
         new ValidationOptions { IncludeAttemptedValues = false });

      await Assert.That(redactedResult.IsInvalid).IsTrue();
      await Assert.That(redactedResult.FirstError.AttemptedValue).IsNull();

      var warningValidator = provider.GetRequiredService<IValidator<RuleSetAndWarningModel>>();
      using var nonBlockingResult = warningValidator.Validate(
         new RuleSetAndWarningModel { SoftNote = "hi" },
         new ValidationOptions { TreatWarningsAsErrors = false });

      await Assert.That(nonBlockingResult.IsValid).IsTrue();
      await Assert.That(nonBlockingResult.HasWarnings).IsTrue();
   }

   [Test]
   public async Task ValidationFailureErrorsAreImmutableAndSingleTruncatedSummaryIncludesNotice()
   {
      var error = new ValidationError("Email", ValidationErrorCodes.Email, "Email is invalid.");
      var failure = new ValidationFailure([error], isTruncated: true);

      await Assert.That(failure.Errors is ValidationError[]).IsFalse();
      await Assert.That(failure.FormatSummary()).Contains("truncated");
   }

   [Test]
   public async Task FailFastPerMemberStopsMemberCustomRulesAndOuterCollectionRulesAfterNestedFailure()
   {
      var model = new MemberFailFastAuditModel
      {
         Code = "AB",
         Addresses =
         [
            new AddressModel("X", "US", "90210"),
            new AddressModel("100 Forge Way", "US", "90210")
         ]
      };

      using var result = model.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(model.CustomCheckCalls).IsEqualTo(0);

      var hasUniqueError = false;

      for (var i = 0; i < result.Errors.Length; i++)
      {
         if (result.Errors[i].Code == ValidationErrorCodes.UniqueItems)
         {
            hasUniqueError = true;
         }
      }

      await Assert.That(hasUniqueError).IsFalse();
   }

   [Test]
   public async Task DictionaryLocalizerHandlesUnclosedLiteralBraceAndFallsBackPastNullTemplate()
   {
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["en"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.Email] = "Value {raw {Property} invalid",
            [ValidationErrorCodes.Required] = "EN fallback {Property}"
         },
         ["de"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.Required] = null!
         }
      });

      var args = new ValidationMessageArgs("Email", "Email");
      await Assert.That(localizer.Format("en", ValidationErrorCodes.Email, "default", in args))
         .IsEqualTo("Value {raw Email invalid");

      var reqArgs = new ValidationMessageArgs("Name", "Name");
      await Assert.That(localizer.Format("de", ValidationErrorCodes.Required, "default", in reqArgs))
         .IsEqualTo("EN fallback Name");
   }

   [Test]
   public async Task InheritedCustomValidatableExecutesValidateCustomExactlyOnce()
   {
      var derived = new CustomValidatableDerivedModel();

      using var result = derived.Validate();

      await Assert.That(derived.CustomValidationCalls).IsEqualTo(1);
      await Assert.That(result.Count).IsEqualTo(1);
      await Assert.That(result.FirstError.Code).IsEqualTo("custom.base_check");
   }

   [Test]
   public async Task PatchExplicitNullRulesPreserveNonNullableDefaultAndMultipleScopedRules()
   {
      var model = new PatchNullAndEqualityAuditModel
      {
         NonNullableWithScopedRule = Patch<string>.Null(),
         MultiScopedNullable = Patch<string?>.Null()
      };

      using var defaultResult = model.Validate();
      await Assert.That(defaultResult.IsInvalid).IsTrue();
      await Assert.That(defaultResult.FirstError.PropertyPath).IsEqualTo(nameof(PatchNullAndEqualityAuditModel.NonNullableWithScopedRule));
      await Assert.That(defaultResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.PatchNullNotAllowed);

      using var createResult = model.Validate(new ValidationOptions { RuleSet = "Create" });
      var foundCreateNull = false;

      for (var i = 0; i < createResult.Errors.Length; i++)
      {
         if (createResult.Errors[i].Code == "create.null")
         {
            foundCreateNull = true;
         }
      }

      await Assert.That(foundCreateNull).IsTrue();
   }

   [Test]
   public async Task PatchEqualToPropertyDetectsMismatchWhenSourceOrTargetIsNull()
   {
      var targetNull = new PatchNullAndEqualityAuditModel
      {
         Secret = null,
         ConfirmSecret = Patch<string?>.Of("top-secret")
      };

      using var targetNullResult = targetNull.Validate();
      await Assert.That(targetNullResult.IsInvalid).IsTrue();
      await Assert.That(targetNullResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.EqualToProperty);

      var sourceNull = new PatchNullAndEqualityAuditModel
      {
         Secret = "top-secret",
         ConfirmSecret = Patch<string?>.Null()
      };

      using var sourceNullResult = sourceNull.Validate();
      await Assert.That(sourceNullResult.IsInvalid).IsTrue();
      await Assert.That(sourceNullResult.FirstError.Code).IsEqualTo(ValidationErrorCodes.EqualToProperty);
   }

   [Test]
   public async Task CustomStructTypeSafeIdRejectsDefaultValueAndCrossFieldGroupUsesDisplayNames()
   {
      var defaultKey = new NamedGroupAndOtherIdModel
      {
         Key = default,
         PrimaryEmail = "ops@beskar.dev"
      };

      using var keyRes = defaultKey.Validate();
      await Assert.That(keyRes.IsInvalid).IsTrue();
      await Assert.That(keyRes.Count).IsEqualTo(3);

      var missingContact = new NamedGroupAndOtherIdModel
      {
         Key = new DateKeyId(new DateOnly(2026, 12, 23))
      };

      using var groupRes = missingContact.Validate();
      await Assert.That(groupRes.IsInvalid).IsTrue();
      await Assert.That(groupRes.FirstError.Message).Contains("primary_email");
      await Assert.That(groupRes.FirstError.Message).Contains("backup_phone");
   }
}
