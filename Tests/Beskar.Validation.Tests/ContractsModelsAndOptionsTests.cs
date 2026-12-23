using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Helpers;
using Beskar.Validation.Json;
using Beskar.Validation.Localization;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class ContractsModelsAndOptionsTests
{
   [Test]
   public async Task OptionalCoversAllThreeStatesConversionsEqualityAndGuards()
   {
      var omitted = Optional<string>.Omitted;
      var explicitNull = Optional<string>.Null();
      var fromNull = Optional<string>.Of(null!);
      Optional<string> implicitVal = "beskar";
      Optional<string> implicitNull = (string)null!;

      await Assert.That(omitted.State).IsEqualTo(OptionalState.Omitted);
      await Assert.That(omitted.IsOmitted).IsTrue();
      await Assert.That(omitted.IsSpecified).IsFalse();
      await Assert.That(omitted.IsNull).IsFalse();
      await Assert.That(omitted.HasValue).IsFalse();
      await Assert.That(omitted.ValueOrDefault).IsNull();
      await Assert.That(omitted.TryGetValue(out var omittedOut)).IsFalse();
      await Assert.That(omittedOut).IsNull();
      await Assert.That(omitted.GetValueOrDefault("fallback")).IsEqualTo("fallback");
      await Assert.That(omitted.ToString()).IsEqualTo("Omitted");
      Assert.Throws<InvalidOperationException>(() => _ = omitted.Value);

      await Assert.That(explicitNull.State).IsEqualTo(OptionalState.Null);
      await Assert.That(explicitNull.IsSpecified).IsTrue();
      await Assert.That(explicitNull.IsNull).IsTrue();
      await Assert.That(explicitNull.HasValue).IsFalse();
      await Assert.That(explicitNull.GetValueOrDefault("fallback")).IsEqualTo("fallback");
      await Assert.That(explicitNull.ToString()).IsEqualTo("Null");
      await Assert.That(explicitNull == fromNull).IsTrue();
      await Assert.That(explicitNull == implicitNull).IsTrue();
      await Assert.That(explicitNull != omitted).IsTrue();
      await Assert.That(explicitNull.Equals((object)fromNull)).IsTrue();
      await Assert.That(explicitNull.Equals("other")).IsFalse();
      await Assert.That(explicitNull.GetHashCode()).IsEqualTo(fromNull.GetHashCode());
      Assert.Throws<InvalidOperationException>(() => _ = explicitNull.Value);

      await Assert.That(implicitVal.State).IsEqualTo(OptionalState.Value);
      await Assert.That(implicitVal.IsSpecified).IsTrue();
      await Assert.That(implicitVal.HasValue).IsTrue();
      await Assert.That(implicitVal.Value).IsEqualTo("beskar");
      await Assert.That(implicitVal.ValueOrDefault).IsEqualTo("beskar");
      await Assert.That(implicitVal.TryGetValue(out var valOut)).IsTrue();
      await Assert.That(valOut).IsEqualTo("beskar");
      await Assert.That(implicitVal.GetValueOrDefault("fallback")).IsEqualTo("beskar");
      await Assert.That(implicitVal.ToString()).IsEqualTo("beskar");
      await Assert.That(implicitVal == Optional<string>.Of("beskar")).IsTrue();
      await Assert.That(implicitVal != Optional<string>.Of("other")).IsTrue();
      await Assert.That(implicitVal.GetHashCode()).IsEqualTo(Optional<string>.Of("beskar").GetHashCode());

      await Assert.That(omitted.Map(static s => s.Length).IsOmitted).IsTrue();
      await Assert.That(explicitNull.Map(static s => s.Length).IsNull).IsTrue();
      await Assert.That(implicitVal.Map(static s => s.Length)).IsEqualTo(Optional<int>.Of(6));
      Assert.Throws<ArgumentNullException>(() => omitted.Map<int>(null!));

      await Assert.That(omitted.ToPatch().IsOmitted).IsTrue();
      await Assert.That(explicitNull.ToPatch().IsNull).IsTrue();
      await Assert.That(implicitVal.ToPatch()).IsEqualTo(Patch<string>.Of("beskar"));
   }

   [Test]
   public async Task PatchCoversAllThreeStatesApplyHelpersMapAndGuards()
   {
      var omitted = Patch<string>.Omitted;
      var explicitNull = Patch<string>.Null();
      Patch<string> value = "updated";

      await Assert.That(omitted.IsOmitted).IsTrue();
      await Assert.That(omitted.IsSpecified).IsFalse();
      await Assert.That(omitted.ToString()).IsEqualTo("Omitted");
      Assert.Throws<InvalidOperationException>(() => _ = omitted.Value);

      await Assert.That(explicitNull.IsNull).IsTrue();
      await Assert.That(explicitNull.IsSpecified).IsTrue();
      await Assert.That(explicitNull.ToString()).IsEqualTo("Null");
      await Assert.That(explicitNull == Patch<string>.Of(null!)).IsTrue();
      await Assert.That(explicitNull != omitted).IsTrue();
      await Assert.That(explicitNull.Equals((object)Patch<string>.Null())).IsTrue();
      await Assert.That(explicitNull.Equals(42)).IsFalse();
      await Assert.That(explicitNull.GetHashCode()).IsEqualTo(Patch<string>.Null().GetHashCode());
      Assert.Throws<InvalidOperationException>(() => _ = explicitNull.Value);

      await Assert.That(value.HasValue).IsTrue();
      await Assert.That(value.Value).IsEqualTo("updated");
      await Assert.That(value.ValueOrDefault).IsEqualTo("updated");
      await Assert.That(value.TryGetValue(out var vOut)).IsTrue();
      await Assert.That(vOut).IsEqualTo("updated");
      await Assert.That(omitted.TryGetValue(out _)).IsFalse();
      await Assert.That(value.ToString()).IsEqualTo("updated");
      await Assert.That(value.GetHashCode()).IsEqualTo(Patch<string>.Of("updated").GetHashCode());

      string? target = "initial";
      await Assert.That(omitted.TryApply(ref target)).IsFalse();
      await Assert.That(target).IsEqualTo("initial");

      await Assert.That(value.TryApply(ref target)).IsTrue();
      await Assert.That(target).IsEqualTo("updated");

      await Assert.That(explicitNull.TryApply(ref target)).IsTrue();
      await Assert.That(target).IsNull();

      var applied = new List<string?>();
      omitted.ApplyTo(v => applied.Add(v));
      explicitNull.ApplyTo(v => applied.Add(v));
      value.ApplyTo(v => applied.Add(v));
      await Assert.That(applied.Count).IsEqualTo(2);
      await Assert.That(applied[0]).IsNull();
      await Assert.That(applied[1]).IsEqualTo("updated");

      var onlyValues = new List<string>();
      omitted.ApplyIfHasValue(v => onlyValues.Add(v));
      explicitNull.ApplyIfHasValue(v => onlyValues.Add(v));
      value.ApplyIfHasValue(v => onlyValues.Add(v));
      await Assert.That(onlyValues.Count).IsEqualTo(1);
      await Assert.That(onlyValues[0]).IsEqualTo("updated");

      Assert.Throws<ArgumentNullException>(() => omitted.ApplyTo(null!));
      Assert.Throws<ArgumentNullException>(() => omitted.ApplyIfHasValue(null!));
      Assert.Throws<ArgumentNullException>(() => omitted.Map<int>(null!));

      await Assert.That(omitted.Map(static s => s.Length).IsOmitted).IsTrue();
      await Assert.That(explicitNull.Map(static s => s.Length).IsNull).IsTrue();
      await Assert.That(value.Map(static s => s.Length)).IsEqualTo(Patch<int>.Of(7));

      await Assert.That(omitted.ToOptional().IsOmitted).IsTrue();
      await Assert.That(explicitNull.ToOptional().IsNull).IsTrue();
      await Assert.That(value.ToOptional()).IsEqualTo(Optional<string>.Of("updated"));
   }

   [Test]
   public async Task ValidationOptionsMergeWithAndEffectivePropertiesHonorExplicitOptOuts()
   {
      var clockA = new TestClock(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
      var clockB = new TestClock(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));

      var empty = default(ValidationOptions);
      await Assert.That(empty.EffectiveMaxErrors).IsEqualTo(ValidationOptions.DefaultMaxErrors);
      await Assert.That(empty.EffectiveMaxDepth).IsEqualTo(ValidationOptions.DefaultMaxDepth);
      await Assert.That(empty.EffectiveLanguage).IsEqualTo("en");
      await Assert.That(empty.EffectiveTimeProvider).IsEqualTo(TimeProvider.System);

      var negative = new ValidationOptions { MaxErrors = -5, MaxDepth = -1, Language = "   " };
      await Assert.That(negative.EffectiveMaxErrors).IsEqualTo(ValidationOptions.DefaultMaxErrors);
      await Assert.That(negative.EffectiveMaxDepth).IsEqualTo(ValidationOptions.DefaultMaxDepth);
      await Assert.That(negative.EffectiveLanguage).IsEqualTo("en");

      var baseOpts = new ValidationOptions
      {
         FailureMode = ValidationFailureMode.FailFast,
         MaxErrors = 12,
         MaxDepth = 6,
         RuleSet = "Base",
         Language = "de",
         TimeProvider = clockA,
         IncludeAttemptedValues = true,
         TreatWarningsAsErrors = true
      };

      var same = baseOpts.MergeWith(default);
      await Assert.That(same).IsEqualTo(baseOpts);

      var optOuts = new ValidationOptions
      {
         FailureMode = ValidationFailureMode.CollectAll,
         IncludeAttemptedValues = false,
         TreatWarningsAsErrors = false
      };

      var mergedOptOuts = baseOpts.MergeWith(in optOuts);
      await Assert.That(mergedOptOuts.FailureMode).IsEqualTo(ValidationFailureMode.CollectAll);
      await Assert.That(mergedOptOuts.HasExplicitFailureMode).IsTrue();
      await Assert.That(mergedOptOuts.IncludeAttemptedValues).IsFalse();
      await Assert.That(mergedOptOuts.HasExplicitIncludeAttemptedValues).IsTrue();
      await Assert.That(mergedOptOuts.TreatWarningsAsErrors).IsFalse();
      await Assert.That(mergedOptOuts.HasExplicitTreatWarningsAsErrors).IsTrue();
      await Assert.That(mergedOptOuts.MaxErrors).IsEqualTo(12);
      await Assert.That(mergedOptOuts.MaxDepth).IsEqualTo(6);
      await Assert.That(mergedOptOuts.RuleSet).IsEqualTo("Base");
      await Assert.That(mergedOptOuts.Language).IsEqualTo("de");
      await Assert.That(mergedOptOuts.TimeProvider).IsEqualTo(clockA);

      var partialOverride = new ValidationOptions
      {
         MaxErrors = 3,
         MaxDepth = 2,
         RuleSet = "Strict",
         Language = "fr",
         TimeProvider = clockB
      };

      var mergedPartial = baseOpts.MergeWith(in partialOverride);
      await Assert.That(mergedPartial.FailureMode).IsEqualTo(ValidationFailureMode.FailFast);
      await Assert.That(mergedPartial.IncludeAttemptedValues).IsTrue();
      await Assert.That(mergedPartial.TreatWarningsAsErrors).IsTrue();
      await Assert.That(mergedPartial.MaxErrors).IsEqualTo(3);
      await Assert.That(mergedPartial.MaxDepth).IsEqualTo(2);
      await Assert.That(mergedPartial.RuleSet).IsEqualTo("Strict");
      await Assert.That(mergedPartial.Language).IsEqualTo("fr");
      await Assert.That(mergedPartial.TimeProvider).IsEqualTo(clockB);

      var modelDefaultApplied = ValidationOptions.Default.WithModelDefaults<FailFastModel>();
      await Assert.That(modelDefaultApplied.FailureMode).IsEqualTo(ValidationFailureMode.FailFast);

      var explicitCollectAll = new ValidationOptions { FailureMode = ValidationFailureMode.CollectAll };
      await Assert.That(explicitCollectAll.WithModelDefaults<FailFastModel>().FailureMode).IsEqualTo(ValidationFailureMode.CollectAll);
   }

   [Test]
   [Arguments(null, null, true)]
   [Arguments("", null, true)]
   [Arguments("   ", "   ", true)]
   [Arguments(null, "Create", false)]
   [Arguments("", "Create", false)]
   [Arguments("Create", "Create", true)]
   [Arguments("create", "CREATE", true)]
   [Arguments("Create, Update", "Update", true)]
   [Arguments("Create,Update", "Delete, Update", true)]
   [Arguments("Create,Update", "Delete,Admin", false)]
   [Arguments("*", "Create", true)]
   [Arguments("Admin, *", "Anything", true)]
   [Arguments("  Admin , Create ", " create ", true)]
   public async Task ContextMatchesRuleSetHandlesWildcardsListsAndCasing(string? activeRuleSet, string? targetRuleSet, bool expected)
   {
      var options = new ValidationOptions { RuleSet = activeRuleSet };
      var syncCtx = new ValidationContext(in options);
      var asyncCtx = new AsyncValidationContext(in options);

      await Assert.That(syncCtx.MatchesRuleSet(targetRuleSet)).IsEqualTo(expected);
      await Assert.That(asyncCtx.MatchesRuleSet(targetRuleSet)).IsEqualTo(expected);
   }

   [Test]
   public async Task ValidationContextHandlesDeepPathOverflowDepthCapAndAbort()
   {
      var options = new ValidationOptions
      {
         MaxDepth = 15,
         MaxErrors = 4,
         IncludeAttemptedValues = true
      };

      var ctx = new ValidationContext(in options);

      for (var i = 0; i < 10; i++)
      {
         ctx.PushProperty($"Node{i}");
      }

      ctx.PushIndex(3);
      ctx.PushKey("meta");
      ctx.AddError("Leaf", "test.deep", "Deep failure", attemptedValue: "secret", isSensitive: true);

      for (var i = 0; i < 12; i++)
      {
         ctx.PopSegment();
      }

      using var result = ctx.Complete();

      await Assert.That(result.Count).IsEqualTo(1);
      await Assert.That(result.FirstError.PropertyPath)
         .IsEqualTo("Node0.Node1.Node2.Node3.Node4.Node5.Node6.Node7.Node8.Node9[3][meta].Leaf");
      await Assert.That(result.FirstError.AttemptedValue).IsEqualTo("[REDACTED]");

      var abortedCtx = new ValidationContext(in options);
      abortedCtx.AddError("X", "test.abort", "Aborted");
      abortedCtx.Abort();

      var afterAbort = abortedCtx.Complete();
      await Assert.That(afterAbort.IsValid).IsTrue();
      await Assert.That(afterAbort.Count).IsEqualTo(0);
   }

   [Test]
   public async Task AsyncValidationContextCoversImportTruncationAbortAndFailFast()
   {
      var syncOptions = new ValidationOptions { MaxErrors = 2, TreatWarningsAsErrors = true };
      var syncCtx = new ValidationContext(in syncOptions);
      syncCtx.AddError("A", "c1", "w1", ValidationSeverity.Warning);
      syncCtx.AddError("B", "c2", "w2", ValidationSeverity.Warning);
      syncCtx.AddError("C", "c3", "w3", ValidationSeverity.Warning);

      using var syncResult = syncCtx.Complete();
      await Assert.That(syncResult.IsTruncated).IsTrue();

      var asyncOptions = new ValidationOptions
      {
         MaxErrors = 3,
         FailureMode = ValidationFailureMode.FailFast,
         IncludeAttemptedValues = true,
         TreatWarningsAsErrors = true
      };

      var asyncCtx = new AsyncValidationContext(in asyncOptions);
      asyncCtx.Import(in syncResult);

      await Assert.That(asyncCtx.ErrorCount).IsEqualTo(2);
      await Assert.That(asyncCtx.HasErrors).IsTrue();
      await Assert.That(asyncCtx.IsTruncated).IsTrue();
      await Assert.That(asyncCtx.ShouldStop).IsTrue();

      asyncCtx.AddError("D", "c4", "ignored because truncated");
      await Assert.That(asyncCtx.ErrorCount).IsEqualTo(2);

      using var asyncResult = asyncCtx.Complete();
      await Assert.That(asyncResult.Count).IsEqualTo(2);
      await Assert.That(asyncResult.IsTruncated).IsTrue();
      await Assert.That(asyncResult.WarningsPromotedToErrors).IsTrue();

      var aborted = new AsyncValidationContext(new ValidationOptions { IncludeAttemptedValues = true });
      aborted.AddError("Parent.SecretField", "c.secret", "bad", attemptedValue: "pw", isSensitive: true);
      aborted.Abort();
      using var afterAbort = aborted.Complete();
      await Assert.That(afterAbort.Count).IsEqualTo(0);
   }

   [Test]
   public async Task PooledResultFailureAndProblemDetailsCoverLargeErrorSetsAndAllWriters()
   {
      var errors = new ValidationError[70];

      for (var i = 0; i < 66; i++)
      {
         errors[i] = new ValidationError(i % 2 == 0 ? "EvenField" : $"Field{i}", $"code.{i}", $"Msg {i}");
      }

      errors[66] = new ValidationError("WarnField", "code.warn", "Warning msg", ValidationSeverity.Warning);
      errors[67] = new ValidationError("InfoField", "code.info", "Info msg", ValidationSeverity.Info);
      errors[68] = new ValidationError("", "code.root", "Root msg");
      errors[69] = new ValidationError("WarnField", "code.warn2", "Second warn", ValidationSeverity.Warning);

      var failure = new ValidationFailure(errors, isTruncated: true, warningsPromotedToErrors: false);
      await Assert.That(failure.Count).IsEqualTo(70);
      await Assert.That(failure.HasBlockingErrors).IsTrue();
      await Assert.That(failure.FirstError.Code).IsEqualTo("code.0");
      await Assert.That(failure.ToString()).Contains("truncated at 70 errors");

      var problemOpts = new ValidationProblemOptions
      {
         Type = "https://example.test/problems/validation",
         Title = "Custom Validation Error",
         Status = 422,
         Detail = "Multiple fields failed.",
         Instance = "/orders/123",
         TraceId = "trace-xyz",
         IncludeViolations = true,
         IncludeNonErrors = true
      };

      var details = failure.ToProblemDetails(in problemOpts);
      await Assert.That(details.Status).IsEqualTo(422);
      await Assert.That(details.Detail).IsEqualTo("Multiple fields failed.");
      await Assert.That(details.Instance).IsEqualTo("/orders/123");
      await Assert.That(details.TraceId).IsEqualTo("trace-xyz");
      await Assert.That(details.IsTruncated).IsTrue();
      await Assert.That(details.Errors["EvenField"].Length).IsEqualTo(33);
      await Assert.That(details.Errors["WarnField"].Length).IsEqualTo(2);
      await Assert.That(details.Errors["InfoField"].Length).IsEqualTo(1);
      await Assert.That(details.Violations!.Length).IsEqualTo(70);

      var buf = new ArrayBufferWriter<byte>();

      using (var writer = new Utf8JsonWriter(buf))
      {
         details.WriteTo(writer);
      }

      var roundTripped = JsonSerializer.Deserialize(buf.WrittenSpan, ValidationProblemDetailsJsonContext.Default.ValidationProblemDetails);
      await Assert.That(roundTripped).IsNotNull();
      await Assert.That(roundTripped!.Title).IsEqualTo("Custom Validation Error");
      await Assert.That(roundTripped.Errors["EvenField"].Length).IsEqualTo(33);
      await Assert.That(roundTripped.Violations!.Length).IsEqualTo(70);

      var streamedBuf = new ArrayBufferWriter<byte>();
      ValidationProblemDetails.WriteErrorsJson(streamedBuf, errors, isTruncated: true, in problemOpts);
      using var doc = JsonDocument.Parse(streamedBuf.WrittenMemory);
      await Assert.That(doc.RootElement.GetProperty("errors").GetProperty("EvenField").GetArrayLength()).IsEqualTo(33);
      await Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength()).IsEqualTo(70);
      await Assert.That(doc.RootElement.GetProperty("truncated").GetBoolean()).IsTrue();

      var errorsOnlyBuf = new ArrayBufferWriter<byte>();
      var errorsOnlyOpts = problemOpts with { IncludeNonErrors = false, IncludeViolations = false };
      ValidationProblemDetails.WriteErrorsJson(errorsOnlyBuf, errors, isTruncated: false, in errorsOnlyOpts);
      using var errorsOnlyDoc = JsonDocument.Parse(errorsOnlyBuf.WrittenMemory);
      await Assert.That(errorsOnlyDoc.RootElement.GetProperty("errors").TryGetProperty("WarnField", out _)).IsFalse();
      await Assert.That(errorsOnlyDoc.RootElement.GetProperty("errors").TryGetProperty("InfoField", out _)).IsFalse();
      await Assert.That(errorsOnlyDoc.RootElement.TryGetProperty("violations", out _)).IsFalse();

      var emptyFailure = new ValidationFailure(ReadOnlySpan<ValidationError>.Empty);
      await Assert.That(emptyFailure.FirstError).IsEqualTo(default(ValidationError));
      await Assert.That(emptyFailure.HasBlockingErrors).IsFalse();
      await Assert.That(emptyFailure.FormatSummary()).IsEqualTo("Validation failed.");

      var singleRootFailure = new ValidationFailure(new ValidationError(string.Empty, "c.root", "Root error."));
      await Assert.That(singleRootFailure.FormatSummary()).IsEqualTo("Root error.");

      var singleFieldFailure = new ValidationFailure(new ValidationError("Name", "c.name", "Name required."));
      await Assert.That(singleFieldFailure.FormatSummary()).IsEqualTo("Name: Name required.");

      var validPooled = PooledValidationResult.Valid;
      await Assert.That(validPooled.IsValid).IsTrue();
      await Assert.That(validPooled.HasWarnings).IsFalse();
      await Assert.That(validPooled.IsTruncated).IsFalse();
      await Assert.That(validPooled.Count).IsEqualTo(0);
      await Assert.That(validPooled.FirstError).IsEqualTo(default(ValidationError));
      await Assert.That(validPooled.ToFailure().Count).IsEqualTo(0);
      await Assert.That(validPooled.ToResult("ok").IsSuccess).IsTrue();
      await Assert.That(validPooled.ToVoidResult().IsSuccess).IsTrue();

      var validJsonBuf = new ArrayBufferWriter<byte>();
      validPooled.WriteProblemDetailsJson(validJsonBuf);
      validPooled.WriteProblemDetailsJson(validJsonBuf, default, new JsonWriterOptions { Indented = true });
      await Assert.That(validJsonBuf.WrittenCount).IsGreaterThan(0);
      validPooled.Dispose();
      validPooled.Dispose();
   }

   [Test]
   public async Task DictionaryLocalizerCoversSubtagChainPlaceholdersBracesAndLongTemplates()
   {
      var longSuffix = new string('x', 300);
      var localizer = new DictionaryValidationLocalizer(
         new Dictionary<string, IReadOnlyDictionary<string, string>>
         {
            ["en"] = new Dictionary<string, string>
            {
               ["code.all"] = "{Property}|{Path}|{Min}|{Max}|{Target}|{Extra}|{Unknown}",
               ["code.braces"] = "prefix {outer{Property}} unclosed {end",
               ["code.long"] = "{Property}:" + longSuffix,
               ["code.plain"] = "Plain message"
            },
            ["zh"] = new Dictionary<string, string>
            {
               ["code.subtag"] = "ZH-root"
            },
            ["zh-Hans"] = new Dictionary<string, string>
            {
               ["code.subtag"] = "ZH-Hans-script"
            }
         },
         fallbackLanguage: "en");

      var args = new ValidationMessageArgs("Order.Amount", "Amount", "1", "100", "Limit", "USD");

      await Assert.That(localizer.Format("en", "code.all", "def", in args))
         .IsEqualTo("Amount|Order.Amount|1|100|Limit|USD|{Unknown}");
      await Assert.That(localizer.Format("en", "code.braces", "def", in args))
         .IsEqualTo("prefix {outerAmount} unclosed {end");
      await Assert.That(localizer.Format("en", "code.long", "def", in args))
         .IsEqualTo("Amount:" + longSuffix);
      await Assert.That(localizer.Format("en", "code.plain", "def", in args))
         .IsEqualTo("Plain message");
      await Assert.That(localizer.Format("zh-Hans-CN", "code.subtag", "def", in args))
         .IsEqualTo("ZH-Hans-script");
      await Assert.That(localizer.Format("zh-Hant-TW", "code.subtag", "def", in args))
         .IsEqualTo("ZH-root");
      await Assert.That(localizer.Format("fr-FR", "code.plain", "def", in args))
         .IsEqualTo("Plain message");
      await Assert.That(localizer.Format("fr-FR", "code.missing", "fallback-default", in args))
         .IsEqualTo("fallback-default");

      Assert.Throws<ArgumentNullException>(() => new DictionaryValidationLocalizer(null!));
      Assert.Throws<ArgumentNullException>(() => new DictionaryValidationLocalizer(
         new Dictionary<string, IReadOnlyDictionary<string, string>> { ["en"] = null! }));
   }

   [Test]
   public async Task RuntimeHelpersHandleGenericPopulationAndCultureInvariantFormatting()
   {
      string? nullStr = null;
      string emptyStr = "";
      string wsStr = "   ";
      string textStr = "ok";
      object boxedWs = "   ";
      object boxedText = "ok";
      object? nullObj = null;
      var number = 42;

      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in nullStr, false)).IsFalse();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in emptyStr, false)).IsFalse();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in emptyStr, true)).IsFalse();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in wsStr, false)).IsFalse();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in wsStr, true)).IsTrue();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in textStr, false)).IsTrue();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in boxedWs, false)).IsFalse();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in boxedWs, true)).IsTrue();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in boxedText, false)).IsTrue();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in nullObj, false)).IsFalse();
      await Assert.That(ValidationRuntimeHelpers.IsPopulatedGeneric(in number, false)).IsTrue();

      var previousCulture = CultureInfo.CurrentCulture;

      try
      {
         CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
         var dec = 1234.56m;

         await Assert.That(ValidationRuntimeHelpers.FormatAttempted(in dec, false, false)).IsNull();
         await Assert.That(ValidationRuntimeHelpers.FormatAttempted(in dec, true, true)).IsEqualTo("[REDACTED]");
         await Assert.That(ValidationRuntimeHelpers.FormatAttempted(in dec, true, false)).IsEqualTo("1234.56");
         await Assert.That(ValidationRuntimeHelpers.FormatAttempted(in nullStr, true, false)).IsEqualTo("null");
         await Assert.That(ValidationRuntimeHelpers.FormatAttempted(in textStr, true, false)).IsEqualTo("ok");
      }
      finally
      {
         CultureInfo.CurrentCulture = previousCulture;
      }
   }
}
