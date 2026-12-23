using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Generated;
using Beskar.Validation.Helpers;
using Beskar.Validation.Localization;
using Beskar.Validation.Options;
using Beskar.Validation.Tests.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Beskar.Validation.Tests;

public sealed class DiOptionsLocalizationAndAsyncTests
{
   [Test]
   public async Task GeneratedDiRegistrationsPassValidateScopesAndValidateOnBuild()
   {
      var observer = new RecordingObserver();
      var services = new ServiceCollection();
      services.AddSingleton<TimeProvider>(new TestClock(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero)));
      services
         .AddBeskarValidation()
         .UseObserver(observer)
         .AddGeneratedValidators();

      await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });

      var validator = provider.GetRequiredService<IValidator<AddressModel>>();
      using var invalidResult = validator.Validate(new AddressModel("X", "US", "90210"));

      await Assert.That(invalidResult.IsInvalid).IsTrue();
      await Assert.That(observer.LastModelName).IsEqualTo(nameof(AddressModel));
      await Assert.That(observer.LastErrorCount).IsEqualTo(1);

      await using var scope = provider.CreateAsyncScope();
      var asyncValidator = scope.ServiceProvider.GetRequiredService<IAsyncValidator<AsyncDomainModel>>();
      var asyncRes = await asyncValidator.ValidateToResultAsync(new AsyncDomainModel("taken@beskar.dev"));

      await Assert.That(asyncRes.Failed).IsTrue();
      await Assert.That(asyncRes.Error!.FirstError.Code).IsEqualTo("user.email_taken");
   }

   [Test]
   public async Task ThrowingObserverIsShieldedAndNeverBreaksValidation()
   {
      var throwing = new ThrowingObserver();
      var services = new ServiceCollection();
      services
         .AddBeskarValidation()
         .UseObserver(throwing)
         .AddValidator<AddressModel>();

      await using var provider = services.BuildServiceProvider();
      var validator = provider.GetRequiredService<IValidator<AddressModel>>();

      using var result = validator.Validate(new AddressModel("X", "US", "90210"));

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(throwing.CallCount).IsEqualTo(1);
   }

   [Test]
   public async Task DictionaryLocalizerTranslatesAndSubstitutesTemplates()
   {
      var localizer = new DictionaryValidationLocalizer(
         new Dictionary<string, IReadOnlyDictionary<string, string>>
         {
            ["de"] = new Dictionary<string, string>
            {
               [ValidationErrorCodes.Length] = "{Property} muss zwischen {Min} und {Max} Zeichen lang sein."
            },
            ["en"] = new Dictionary<string, string>
            {
               [ValidationErrorCodes.Length] = "{Property} must be {Min}..{Max}."
            }
         });

      var model = new AddressModel("X", "US", "90210");
      var deOpts = new ValidationOptions { Language = "de-DE" };
      using var result = model.Validate(in deOpts, localizer);

      await Assert.That(result.Count).IsEqualTo(1);
      await Assert.That(result.FirstError.Message).IsEqualTo("Street muss zwischen 2 und 80 Zeichen lang sein.");
   }

   [Test]
   public async Task ValidateBeskarIntegratesWithMicrosoftExtensionsOptions()
   {
      var services = new ServiceCollection();
      services
         .AddOptions<AppConfigOptions>()
         .Configure(o =>
         {
            o.ApiBaseUrl = "http://insecure.local";
            o.MaxConcurrency = 0;
            o.RequestTimeout = TimeSpan.Zero;
         })
         .ValidateBeskar();

      await using var provider = services.BuildServiceProvider();
      var threw = false;
      OptionsValidationException? captured = null;

      try
      {
         _ = provider.GetRequiredService<IOptions<AppConfigOptions>>().Value;
      }
      catch (OptionsValidationException ex)
      {
         threw = true;
         captured = ex;
      }

      await Assert.That(threw).IsTrue();
      await Assert.That(captured!.Failures.Count()).IsEqualTo(3);

      var validServices = new ServiceCollection();
      validServices
         .AddOptions<AppConfigOptions>()
         .Configure(o =>
         {
            o.ApiBaseUrl = "https://api.beskar.dev";
            o.MaxConcurrency = 16;
            o.RequestTimeout = TimeSpan.FromSeconds(15);
         })
         .ValidateBeskar();

      await using var validProvider = validServices.BuildServiceProvider();
      var resolved = validProvider.GetRequiredService<IOptions<AppConfigOptions>>().Value;

      await Assert.That(resolved.MaxConcurrency).IsEqualTo(16);
   }

   [Test]
   public async Task AsyncValidationContextTracksRuleSetsErrorCountTruncationAndVoidResult()
   {
      var opts = new ValidationOptions
      {
         RuleSet = "Create,Admin",
         MaxErrors = 2
      };

      var ctx = new AsyncValidationContext(in opts);

      await Assert.That(ctx.MatchesRuleSet(null)).IsTrue();
      await Assert.That(ctx.MatchesRuleSet("Create")).IsTrue();
      await Assert.That(ctx.MatchesRuleSet("Admin")).IsTrue();
      await Assert.That(ctx.MatchesRuleSet("Delete, Admin")).IsTrue();
      await Assert.That(ctx.MatchesRuleSet("Delete")).IsFalse();

      var wildcardOpts = new ValidationOptions { RuleSet = "*" };
      var wildcardCtx = new AsyncValidationContext(in wildcardOpts);
      await Assert.That(wildcardCtx.MatchesRuleSet("Delete")).IsTrue();

      ctx.AddError("A.B", "code.1", "first");
      ctx.AddError("C.D", "code.2", "second");
      ctx.AddError("E.F", "code.3", "third");

      await Assert.That(ctx.ErrorCount).IsEqualTo(2);
      await Assert.That(ctx.IsTruncated).IsTrue();
      await Assert.That(ctx.ShouldStop).IsTrue();

      using var completed = ctx.Complete();
      await Assert.That(completed.IsTruncated).IsTrue();
      await Assert.That(completed.Count).IsEqualTo(2);

      var syncValidator = new StaticValidator<AsyncDomainModel>();
      var asyncValidator = new CompositeAsyncValidator<AsyncDomainModel>(syncValidator);

      var failVoid = await asyncValidator.ValidateToVoidResultAsync(new AsyncDomainModel("taken@beskar.dev"));
      await Assert.That(failVoid.Failed).IsTrue();
      await Assert.That(failVoid.Error!.FirstError.Code).IsEqualTo("user.email_taken");

      var okVoid = await asyncValidator.ValidateToVoidResultAsync(new AsyncDomainModel("ok@beskar.dev"));
      await Assert.That(okVoid.IsSuccess).IsTrue();
   }

   [Test]
   public async Task ValidationErrorPoolRejectsReturningForeignBuffer()
   {
      var poolA = new ValidationErrorPool(maxSize: 4);
      var poolB = new ValidationErrorPool(maxSize: 4);
      var buffer = poolA.Rent(out var version);

      var threw = false;

      try
      {
         poolB.Return(buffer, version);
      }
      catch (ArgumentException)
      {
         threw = true;
      }
      finally
      {
         var returned = poolA.Return(buffer, version);
         await Assert.That(returned).IsTrue();
         await Assert.That(poolA.Return(buffer, version)).IsFalse();
      }

      await Assert.That(threw).IsTrue();
   }

   [Test]
   public async Task GenericDiUseLocalizerAndUseObserverWireIntoValidators()
   {
      var services = new ServiceCollection();
      services
         .AddBeskarValidation(new ValidationOptions { Language = "fr" })
         .UseLocalizer<GenericDiLocalizer>()
         .UseObserver<GenericDiObserver>()
         .AddValidator<AddressModel>();

      await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateOnBuild = true,
         ValidateScopes = true
      });

      var validator = provider.GetRequiredService<IValidator<AddressModel>>();
      var observer = (GenericDiObserver)provider.GetRequiredService<IValidationObserver>();

      using var result = validator.Validate(new AddressModel("X", "US", "90210"));

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.FirstError.Message).IsEqualTo("[fr:validation.length] Street");
      await Assert.That(observer.Count).IsEqualTo(1);
   }

   [Test]
   public async Task ValidateBeskarFiltersNonBlockingFindingsAndHonorsOptionOverrides()
   {
      var services = new ServiceCollection();
      services
         .AddOptions<MixedSeverityOptionsModel>()
         .Configure(static o => o.Count = 0)
         .ValidateBeskar(new ValidationOptions { RuleSet = "Strict" });

      await using var provider = services.BuildServiceProvider();
      OptionsValidationException? captured = null;

      try
      {
         _ = provider.GetRequiredService<IOptions<MixedSeverityOptionsModel>>().Value;
      }
      catch (OptionsValidationException ex)
      {
         captured = ex;
      }

      await Assert.That(captured).IsNotNull();
      await Assert.That(captured!.Failures.Count()).IsEqualTo(2);
      await Assert.That(captured.Failures.Any(static f => f.Contains("info.hint", StringComparison.Ordinal))).IsFalse();
      await Assert.That(captured.Failures.Any(static f => f.Contains("warn.note", StringComparison.Ordinal))).IsFalse();
      await Assert.That(captured.Failures.Any(static f => f.Contains("StrictSecret", StringComparison.Ordinal))).IsTrue();
      await Assert.That(captured.Failures.Any(static f => f.Contains("Count", StringComparison.Ordinal))).IsTrue();
   }

   [Test]
   public async Task DictionaryLocalizerRejectsNullInnerDictionaryAndMultipleOfOverflowFailsClosed()
   {
      var threw = false;

      try
      {
         _ = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
         {
            ["en"] = null!
         });
      }
      catch (ArgumentNullException)
      {
         threw = true;
      }

      await Assert.That(threw).IsTrue();
      await Assert.That(ValidationFinancialHelpers.IsMultipleOf(double.MaxValue, 0.001d)).IsFalse();
   }

   [Test]
   public async Task DefinedEnumWithKeywordMembersValidatesCleanly()
   {
      var valid = new KeywordEnumModel(KeywordMemberEnum.@class);
      var zero = new KeywordEnumModel(KeywordMemberEnum.@default);
      var undefined = new KeywordEnumModel((KeywordMemberEnum)99);

      await Assert.That(valid.IsValid()).IsTrue();
      await Assert.That(zero.IsValid()).IsFalse();
      await Assert.That(undefined.IsValid()).IsFalse();
   }
}
