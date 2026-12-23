using System.Buffers;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Localization;
using Beskar.Validation.Tests.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Tests;

public sealed class EdgeCasesAndHardeningTests
{
   [Test]
   public async Task PatchWithRequiredAndExplicitNullEmitsSingleRequiredError()
   {
      var model = new HardenedEdgeCaseModel
      {
         RequiredPatchName = Patch<string>.Null()
      };

      using var result = model.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.Count).IsEqualTo(1);
      await Assert.That(result.FirstError.PropertyPath).IsEqualTo("RequiredPatchName");
      await Assert.That(result.FirstError.Code).IsEqualTo(ValidationErrorCodes.Required);
   }

   [Test]
   public async Task AllowedValuesWorksOnDecimalLongAndByteProperties()
   {
      var valid = new HardenedEdgeCaseModel
      {
         Tier = 5m,
         Bucket = 20L,
         Level = 2
      };

      await Assert.That(valid.IsValid()).IsTrue();

      var invalid = new HardenedEdgeCaseModel
      {
         Tier = 3m,
         Bucket = 30L,
         Level = 9
      };

      using var result = invalid.Validate();

      await Assert.That(result.Count).IsEqualTo(3);
      await Assert.That(result.Errors[0].Code).IsEqualTo(ValidationErrorCodes.AllowedValues);
      await Assert.That(result.Errors[1].Code).IsEqualTo(ValidationErrorCodes.AllowedValues);
      await Assert.That(result.Errors[2].Code).IsEqualTo(ValidationErrorCodes.AllowedValues);
   }

   [Test]
   public async Task CrossFieldEqualityHandlesMismatchedNullabilityAndPatchedTargets()
   {
      var omittedPatch = new HardenedEdgeCaseModel
      {
         ExpectedCode = "ABC",
         PatchedCode = Patch<string>.Omitted
      };

      await Assert.That(omittedPatch.IsValid()).IsTrue();

      var matchingPatch = new HardenedEdgeCaseModel
      {
         ExpectedCode = "ABC",
         PatchedCode = Patch<string>.Of("ABC")
      };

      await Assert.That(matchingPatch.IsValid()).IsTrue();

      var mismatchedPatch = new HardenedEdgeCaseModel
      {
         ExpectedCode = "ABC",
         PatchedCode = Patch<string>.Of("XYZ"),
         OptionalDate = null
      };

      using var result = mismatchedPatch.Validate();

      await Assert.That(result.Count).IsEqualTo(2);
      await Assert.That(result.Errors[0].PropertyPath).IsEqualTo("TargetDate");
      await Assert.That(result.Errors[1].PropertyPath).IsEqualTo("ExpectedCode");
   }

   [Test]
   public async Task UniqueItemsKeyPropertyHandlesNullableListAndReadOnlyMemory()
   {
      var line1 = new SkuEntry("AB-100");
      var line2 = new SkuEntry("ab-100");
      var line3 = new SkuEntry("AB-200");

      var okModel = new HardenedEdgeCaseModel
      {
         NullableLines = [null, line1, line3],
         MemoryLines = new[] { line1, line3 }
      };

      await Assert.That(okModel.IsValid()).IsTrue();

      var dupModel = new HardenedEdgeCaseModel
      {
         NullableLines = [null, line1, line2],
         MemoryLines = new[] { line1, line1 }
      };

      using var result = dupModel.Validate();

      await Assert.That(result.Count).IsEqualTo(2);
      await Assert.That(result.Errors[0].PropertyPath).IsEqualTo("NullableLines");
      await Assert.That(result.Errors[1].PropertyPath).IsEqualTo("MemoryLines");
   }

   [Test]
   public async Task ImmutableArrayCollectionValidatesCleanly()
   {
      var invalid = new HardenedEdgeCaseModel
      {
         ImmutableTags = []
      };

      using var result = invalid.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.FirstError.PropertyPath).IsEqualTo("ImmutableTags");
      await Assert.That(result.FirstError.Code).IsEqualTo(ValidationErrorCodes.MinLength);
   }

   [Test]
   public async Task NestedValidateInsideGenericOuterTypeWorks()
   {
      var valid = new GenericOuterContainer<int>.InnerValidatedModel { Name = "Grogu", Payload = 42 };
      await Assert.That(valid.IsValid()).IsTrue();

      var invalid = new GenericOuterContainer<int>.InnerValidatedModel { Name = "A", Payload = 42 };
      using var result = invalid.Validate();
      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.FirstError.Code).IsEqualTo(ValidationErrorCodes.MinLength);
   }

   [Test]
   public async Task RuleSetSupportsCommaSeparatedAndWildcardMatching()
   {
      var model = new RuleSetAndWarningModel { StrictField = null };

      await Assert.That(model.IsValid(ValidationOptions.Default)).IsTrue();
      await Assert.That(model.IsValid(new ValidationOptions { RuleSet = "Other" })).IsTrue();
      await Assert.That(model.IsValid(new ValidationOptions { RuleSet = "Create" })).IsFalse();
      await Assert.That(model.IsValid(new ValidationOptions { RuleSet = "Strict" })).IsFalse();
      await Assert.That(model.IsValid(new ValidationOptions { RuleSet = "Update, Strict" })).IsFalse();
      await Assert.That(model.IsValid(new ValidationOptions { RuleSet = "*" })).IsFalse();
   }

   [Test]
   public async Task TreatWarningsAsErrorsPopulatesRfc7807ErrorsAndViolations()
   {
      var model = new RuleSetAndWarningModel { SoftNote = "hi" };
      var opts = new ValidationOptions { TreatWarningsAsErrors = true };

      using var result = model.Validate(in opts);

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.WarningsPromotedToErrors).IsTrue();

      var problem = result.ToProblemDetails();
      await Assert.That(problem.Errors.ContainsKey("SoftNote")).IsTrue();
      await Assert.That(problem.Violations!.Length).IsEqualTo(1);

      var writer = new ArrayBufferWriter<byte>(256);
      result.WriteProblemDetailsJson(writer);
      var json = Encoding.UTF8.GetString(writer.WrittenSpan);
      using var doc = JsonDocument.Parse(json);

      await Assert.That(doc.RootElement.GetProperty("errors").TryGetProperty("SoftNote", out _)).IsTrue();
      await Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength()).IsEqualTo(1);
   }

   [Test]
   public async Task DictionaryLocalizerSupportsMultiPartBcp47FallbackChain()
   {
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["en"] = new Dictionary<string, string> { [ValidationErrorCodes.Required] = "EN required {Property}" },
         ["zh"] = new Dictionary<string, string> { [ValidationErrorCodes.Required] = "ZH required {Property}" },
         ["zh-Hans"] = new Dictionary<string, string> { [ValidationErrorCodes.Required] = "ZH-HANS required {Property}" }
      });

      var args = new ValidationMessageArgs("Name", "Name");
      await Assert.That(localizer.Format("zh-Hans-CN", ValidationErrorCodes.Required, "default", in args)).IsEqualTo("ZH-HANS required Name");
      await Assert.That(localizer.Format("zh-Hant-TW", ValidationErrorCodes.Required, "default", in args)).IsEqualTo("ZH required Name");
      await Assert.That(localizer.Format("fr-CA", ValidationErrorCodes.Required, "default", in args)).IsEqualTo("EN required Name");
   }

   [Test]
   public async Task NullReturningLocalizerFallsBackToDefaultMessageInSyncAndAsync()
   {
      var localizer = new NullReturningLocalizer();
      var syncModel = new FailFastModel("", "", "");

      using var syncResult = ValidationRunner.Validate(in syncModel, ValidationOptions.Default, localizer);
      await Assert.That(syncResult.FirstError.Message).IsEqualTo("First is required.");

      var asyncCtx = new AsyncValidationContext(ValidationOptions.Default, localizer);
      asyncCtx.AddError("Field", "custom.code", "Fallback async message.");

      using var asyncResult = asyncCtx.Complete();
      await Assert.That(asyncResult.FirstError.Message).IsEqualTo("Fallback async message.");
   }

   [Test]
   public async Task CompositeAsyncValidatorNotifiesObserverExactlyOnce()
   {
      var observer = new RecordingObserver();
      var services = new ServiceCollection();

      services.AddBeskarValidation()
         .UseObserver(observer)
         .AddValidator<AsyncDomainModel>();

      await using var provider = services.BuildServiceProvider();
      await using var scope = provider.CreateAsyncScope();
      var validator = scope.ServiceProvider.GetRequiredService<IAsyncValidator<AsyncDomainModel>>();

      using var res = await validator.ValidateAsync(new AsyncDomainModel("not-an-email"));

      await Assert.That(res.IsInvalid).IsTrue();
      await Assert.That(observer.CallCount).IsEqualTo(1);
   }

   [Test]
   public async Task DeepNestedCollectionMaxDepthReportsAccurateIndexedPath()
   {
      var leaf = new RecursiveTreeModel { Name = "leaf" };
      var mid = new RecursiveTreeModel { Name = "mid", Children = [leaf] };
      var root = new RecursiveTreeModel { Name = "root", Children = [mid] };

      using var result = root.Validate(new ValidationOptions { MaxDepth = 1 });

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.FirstError.Code).IsEqualTo(ValidationErrorCodes.MaxDepth);
      await Assert.That(result.FirstError.PropertyPath).IsEqualTo("Children[0].Children[0]");
   }
}
