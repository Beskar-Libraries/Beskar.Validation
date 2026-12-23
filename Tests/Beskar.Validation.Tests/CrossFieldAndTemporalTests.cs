using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class CrossFieldAndTemporalTests
{
   [Test]
   public async Task CrossFieldRulesEnforceComparisonsGroupsAndConditions()
   {
      var model = new CrossFieldAndConditionModel
      {
         IsCompany = true,
         IsFreeTier = true,
         EnforceStrictPassword = true,
         Password = "short",
         ConfirmPassword = "other",
         OldPassword = "short",
         MinBudget = 100,
         MaxBudget = 50,
         StartDate = new DateOnly(2026, 6, 10),
         EndDate = new DateOnly(2026, 6, 10),
         CompanyName = null,
         BillingPlan = null,
         EnterpriseKey = "ENT-KEY",
         TaxId = "TAX-1",
         PassportNumber = "PASS-1",
         Email = null,
         Phone = null,
         CardLast4 = "4242",
         CardExpiry = null,
         PromoCode = "BASIC10",
         IsPolicyEnabled = false
      };

      using var result = model.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(HasError(result.Errors, "Password", ValidationErrorCodes.MinLength)).IsTrue();
      await Assert.That(HasError(result.Errors, "ConfirmPassword", ValidationErrorCodes.EqualToProperty)).IsTrue();
      await Assert.That(HasError(result.Errors, "OldPassword", ValidationErrorCodes.NotEqualToProperty)).IsTrue();
      await Assert.That(HasError(result.Errors, "MaxBudget", ValidationErrorCodes.GreaterThanOrEqualToProperty)).IsTrue();
      await Assert.That(HasError(result.Errors, "EndDate", ValidationErrorCodes.GreaterThanProperty)).IsTrue();
      await Assert.That(HasError(result.Errors, "CompanyName", ValidationErrorCodes.Required)).IsTrue();
      await Assert.That(HasError(result.Errors, "EnterpriseKey", ValidationErrorCodes.Prohibited)).IsTrue();
      await Assert.That(HasError(result.Errors, "", ValidationErrorCodes.MutuallyExclusive)).IsTrue();
      await Assert.That(HasError(result.Errors, "", ValidationErrorCodes.AtLeastOneRequired)).IsTrue();
      await Assert.That(HasError(result.Errors, "", ValidationErrorCodes.AllOrNone)).IsTrue();
      await Assert.That(HasError(result.Errors, "PromoCode", "promo.bad")).IsTrue();
      await Assert.That(HasError(result.Errors, "", "policy.invalid")).IsTrue();
   }

   [Test]
   public async Task RuleSetAndWarningSeverityBehaveDeterministically()
   {
      var model = new CrossFieldAndConditionModel
      {
         IsFreeTier = true,
         Password = "password123",
         ConfirmPassword = "password123",
         OldPassword = "oldpassword123",
         MinBudget = 10,
         MaxBudget = 20,
         StartDate = new DateOnly(2026, 6, 1),
         EndDate = new DateOnly(2026, 6, 2),
         Email = "user@beskar.dev",
         Notes = "short",
         IsPolicyEnabled = true
      };

      using var defaultResult = model.Validate();
      await Assert.That(defaultResult.IsValid).IsTrue();
      await Assert.That(defaultResult.HasWarnings).IsFalse();

      var strictOptions = new ValidationOptions { RuleSet = "Strict" };
      using var warningResult = model.Validate(in strictOptions);
      await Assert.That(warningResult.IsValid).IsTrue();
      await Assert.That(warningResult.HasWarnings).IsTrue();
      await Assert.That(warningResult.Count).IsEqualTo(1);
      await Assert.That(warningResult.FirstError.Severity).IsEqualTo(ValidationSeverity.Warning);

      var promotedOptions = new ValidationOptions { RuleSet = "Strict", TreatWarningsAsErrors = true };
      using var promotedResult = model.Validate(in promotedOptions);
      await Assert.That(promotedResult.IsInvalid).IsTrue();
   }

   [Test]
   public async Task TemporalRulesUseInjectedTimeProviderDeterministically()
   {
      var clock = new TestClock(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
      var opts = new ValidationOptions { TimeProvider = clock };

      var valid = new TemporalModel
      {
         CreatedAt = new DateTimeOffset(2026, 12, 23, 11, 59, 0, TimeSpan.Zero),
         ExpiresAt = new DateTimeOffset(2026, 12, 23, 12, 30, 0, TimeSpan.Zero),
         RecentEvent = new DateTimeOffset(2026, 12, 23, 11, 30, 0, TimeSpan.Zero),
         UpcomingEvent = new DateTimeOffset(2026, 12, 23, 12, 30, 0, TimeSpan.Zero),
         BirthDate = new DateOnly(2008, 12, 23),
         Timeout = TimeSpan.FromSeconds(30)
      };

      await Assert.That(valid.IsValid(in opts)).IsTrue();

      var invalid = new TemporalModel
      {
         CreatedAt = new DateTimeOffset(2026, 12, 23, 13, 0, 0, TimeSpan.Zero),
         ExpiresAt = new DateTimeOffset(2026, 12, 23, 11, 0, 0, TimeSpan.Zero),
         RecentEvent = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero),
         UpcomingEvent = new DateTimeOffset(2026, 12, 23, 15, 0, 0, TimeSpan.Zero),
         BirthDate = new DateOnly(2008, 12, 24),
         Timeout = TimeSpan.FromSeconds(1)
      };

      using var result = invalid.Validate(in opts);

      await Assert.That(result.Count).IsEqualTo(6);
      await Assert.That(HasError(result.Errors, "CreatedAt", ValidationErrorCodes.InPast)).IsTrue();
      await Assert.That(HasError(result.Errors, "ExpiresAt", ValidationErrorCodes.InFuture)).IsTrue();
      await Assert.That(HasError(result.Errors, "RecentEvent", ValidationErrorCodes.WithinPast)).IsTrue();
      await Assert.That(HasError(result.Errors, "UpcomingEvent", ValidationErrorCodes.WithinFuture)).IsTrue();
      await Assert.That(HasError(result.Errors, "BirthDate", ValidationErrorCodes.MinAge)).IsTrue();
      await Assert.That(HasError(result.Errors, "Timeout", ValidationErrorCodes.Range)).IsTrue();
   }

   [Test]
   public async Task ItemRulesAndDictionaryValidationReportExactIndexedAndKeyedPaths()
   {
      var model = new ItemRulesAndDictModel
      {
         Tags = ["ok", null, "a", "OK"],
         Recipients = ["good@beskar.dev", "bad-email"],
         Scores = [10, 150],
         AllowedStatuses = [OrderStatus.Draft, OrderStatus.Unknown],
         OrderIds = new[] { new OrderId(Guid.NewGuid()), OrderId.Empty },
         NamedAddresses = new Dictionary<string, AddressModel?>
         {
            ["home"] = new AddressModel("X", "US", "90210"),
            ["office"] = null
         }
      };

      using var result = model.Validate();

      await Assert.That(HasError(result.Errors, "Tags[1]", ValidationErrorCodes.NotNull)).IsTrue();
      await Assert.That(HasError(result.Errors, "Tags[2]", ValidationErrorCodes.Length)).IsTrue();
      await Assert.That(HasError(result.Errors, "Tags", ValidationErrorCodes.UniqueItems)).IsTrue();
      await Assert.That(HasError(result.Errors, "Recipients[1]", ValidationErrorCodes.Email)).IsTrue();
      await Assert.That(HasError(result.Errors, "Scores[1]", ValidationErrorCodes.Range)).IsTrue();
      await Assert.That(HasError(result.Errors, "AllowedStatuses[1]", ValidationErrorCodes.DefinedEnum)).IsTrue();
      await Assert.That(HasError(result.Errors, "OrderIds[1]", ValidationErrorCodes.TypeSafeIdEmpty)).IsTrue();
      await Assert.That(HasError(result.Errors, "NamedAddresses[home].Street", ValidationErrorCodes.Length)).IsTrue();
      await Assert.That(HasError(result.Errors, "NamedAddresses[office]", ValidationErrorCodes.NotNull)).IsTrue();
   }

   private static bool HasError(ReadOnlySpan<ValidationError> errors, string path, string code)
   {
      for (var i = 0; i < errors.Length; i++)
      {
         if (errors[i].PropertyPath == path && errors[i].Code == code)
         {
            return true;
         }
      }

      return false;
   }
}
