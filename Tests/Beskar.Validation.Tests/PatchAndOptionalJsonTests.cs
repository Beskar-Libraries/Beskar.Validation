using System.Text.Json;
using System.Text.Json.Serialization;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Generated;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class PatchAndOptionalJsonTests
{
   [Test]
   public async Task PatchDistinguishesOmittedExplicitNullAndConcreteValuesInJson()
   {
      var options = CreateAotJsonOptions();
      var json = """
      {
         "displayName": null,
         "backupEmail": null,
         "age": null,
         "optionalAge": null,
         "requiredTenantId": "7",
         "nickname": null,
         "tag": null,
         "explicitlyNullableNote": null
      }
      """;

      var model = JsonSerializer.Deserialize(json, new PatchCustomerJsonContext(options).PatchCustomerRequest)!;

      await Assert.That(model.DisplayName.State).IsEqualTo(OptionalState.Null);
      await Assert.That(model.BackupEmail.State).IsEqualTo(OptionalState.Null);
      await Assert.That(model.Age.State).IsEqualTo(OptionalState.Null);
      await Assert.That(model.OptionalAge.State).IsEqualTo(OptionalState.Null);
      await Assert.That(model.PrimaryOrderId.State).IsEqualTo(OptionalState.Omitted);
      await Assert.That(model.RequiredTenantId.State).IsEqualTo(OptionalState.Value);
      await Assert.That(model.RequiredTenantId.Value.Value).IsEqualTo(7);
      await Assert.That(model.BillingAddress.State).IsEqualTo(OptionalState.Omitted);
      await Assert.That(model.Nickname.State).IsEqualTo(OptionalState.Null);
      await Assert.That(model.Tag.State).IsEqualTo(OptionalState.Null);
      await Assert.That(model.ExplicitlyNullableNote.State).IsEqualTo(OptionalState.Null);

      using var result = model.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(HasError(result.Errors, "DisplayName", ValidationErrorCodes.PatchNullNotAllowed)).IsTrue();
      await Assert.That(HasError(result.Errors, "Age", ValidationErrorCodes.PatchNullNotAllowed)).IsTrue();
      await Assert.That(HasError(result.Errors, "Tag", ValidationErrorCodes.PatchNullNotAllowed)).IsTrue();
      await Assert.That(HasPath(result.Errors, "BackupEmail")).IsFalse();
      await Assert.That(HasPath(result.Errors, "OptionalAge")).IsFalse();
      await Assert.That(HasPath(result.Errors, "PrimaryOrderId")).IsFalse();
      await Assert.That(HasPath(result.Errors, "Nickname")).IsFalse();
      await Assert.That(HasPath(result.Errors, "ExplicitlyNullableNote")).IsFalse();
   }

   [Test]
   public async Task PatchOmittedFieldsSkipValueRulesUnlessRequiredOrMustBeSpecified()
   {
      var options = CreateAotJsonOptions();
      var json = "{}";

      var model = JsonSerializer.Deserialize(json, new PatchCustomerJsonContext(options).PatchCustomerRequest)!;

      using var result = model.Validate();

      await Assert.That(result.Count).IsEqualTo(2);
      await Assert.That(HasError(result.Errors, "RequiredTenantId", ValidationErrorCodes.Required)).IsTrue();
      await Assert.That(HasError(result.Errors, "Nickname", ValidationErrorCodes.PatchOmitted)).IsTrue();
   }

   [Test]
   public async Task PatchSpecifiedValuesRunInnerAndNestedValidators()
   {
      var options = CreateAotJsonOptions();
      var json = """
      {
         "displayName": "A",
         "backupEmail": "not-email",
         "age": 150,
         "requiredTenantId": "0",
         "nickname": "ok",
         "billingAddress": {
            "street": "X",
            "country": "US",
            "postalCode": "12345"
         }
      }
      """;

      var model = JsonSerializer.Deserialize(json, new PatchCustomerJsonContext(options).PatchCustomerRequest)!;

      using var result = model.Validate();

      await Assert.That(HasError(result.Errors, "DisplayName", ValidationErrorCodes.Length)).IsTrue();
      await Assert.That(HasError(result.Errors, "BackupEmail", ValidationErrorCodes.Email)).IsTrue();
      await Assert.That(HasError(result.Errors, "Age", ValidationErrorCodes.Range)).IsTrue();
      await Assert.That(HasError(result.Errors, "RequiredTenantId", ValidationErrorCodes.TypeSafeIdEmpty)).IsTrue();
      await Assert.That(HasError(result.Errors, "BillingAddress.Street", ValidationErrorCodes.Length)).IsTrue();
   }

   [Test]
   public async Task PatchApplyHelpersAndRoundTripSerializationPreserveTriState()
   {
      var target = "initial";
      var omitted = Patch<string>.Omitted;
      await Assert.That(omitted.TryApply(ref target)).IsFalse();
      await Assert.That(target).IsEqualTo("initial");

      var clear = Patch<string?>.Null();
      string? nullableTarget = "existing";
      await Assert.That(clear.TryApply(ref nullableTarget)).IsTrue();
      await Assert.That(nullableTarget).IsNull();

      var update = Patch<string>.Of("updated");
      await Assert.That(update.TryApply(ref target)).IsTrue();
      await Assert.That(target).IsEqualTo("updated");

      var options = CreateAotJsonOptions();
      var request = new PatchCustomerRequest
      {
         DisplayName = Patch<string>.Of("Din Djarin"),
         BackupEmail = Patch<string?>.Null(),
         RequiredTenantId = Patch<TenantId>.Of(new TenantId(9)),
         Nickname = Optional<string?>.Of("Mando")
      };

      var serialized = JsonSerializer.Serialize(request, new PatchCustomerJsonContext(options).PatchCustomerRequest);
      await Assert.That(serialized).Contains("\"displayName\":\"Din Djarin\"");
      await Assert.That(serialized).Contains("\"backupEmail\":null");
      await Assert.That(serialized).DoesNotContain("\"age\"");
   }

   private static JsonSerializerOptions CreateAotJsonOptions()
   {
      var options = new JsonSerializerOptions
      {
         PropertyNameCaseInsensitive = true,
         PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
         DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
      };

      options.AddGeneratedValidationJsonConverters();
      return options;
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

   private static bool HasPath(ReadOnlySpan<ValidationError> errors, string path)
   {
      for (var i = 0; i < errors.Length; i++)
      {
         if (errors[i].PropertyPath == path)
         {
            return true;
         }
      }

      return false;
   }
}
