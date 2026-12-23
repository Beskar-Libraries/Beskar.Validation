using Beskar.Pipelines;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Pipelines.DependencyInjection;
using Beskar.Pipelines.Transports;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization;
using Beskar.Validation.Pipelines.DependencyInjection;
using Beskar.Validation.Pipelines.Options;
using Beskar.Validation.Pipelines.Stages;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class PipelineComprehensiveTests
{
   [Test]
   public async Task PipelineOptionsControlStoreFailureFormatSummaryMaxErrorsAndAttemptedValues()
   {
      var observer = new PipelineRecordingObserver();
      var services = new ServiceCollection();
      services.AddSingleton(new ShipmentCounter());
      services
         .AddBeskarValidation()
         .UseObserver(observer)
         .AddGeneratedValidators();

      services
         .AddBeskarPipelines()
         .UseBeskarValidation(static opts =>
         {
            opts.StoreFailureInContext = false;
            opts.FormatAllErrorsInMessage = false;
            opts.MaxErrors = 1;
            opts.IncludeAttemptedValues = true;
         })
         .AddGeneratedPipelineHandlers();

      await using var provider = services.BuildServiceProvider();
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      var stage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<CreateShipmentCommand, PipelineResult<Guid>>>();

      var context = dispatcher.RentContext(new InMemoryTransportContext());

      try
      {
         var next = new StubPipelineNext<CreateShipmentCommand, PipelineResult<Guid>>((_, _, _) =>
            ValueTask.FromResult(PipelineResult<Guid>.Ok(Guid.NewGuid())));

         var invalid = new CreateShipmentCommand(new ShipmentId(Guid.NewGuid()), "bad-email", 0);
         var res = await stage.ExecuteAsync(invalid, context, next, CancellationToken.None);

         await Assert.That(res.IsFailure).IsTrue();
         await Assert.That(context.SuppressRetry).IsTrue();
         await Assert.That(context.TryGetValidationFailure(out _)).IsFalse();
         await Assert.That(res.Error.Message.Contains("WeightKg", StringComparison.Ordinal)).IsFalse();
         await Assert.That(observer.CallCount).IsEqualTo(1);
         await Assert.That(observer.LastWasTruncated).IsTrue();
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }

   [Test]
   public async Task PipelineOptionsHonorTreatWarningsAsErrorsAndRuleSet()
   {
      var defaultServices = new ServiceCollection();
      defaultServices.AddSingleton(new ShipmentCounter());
      defaultServices.AddBeskarValidation().AddGeneratedValidators();
      defaultServices.AddBeskarPipelines().UseBeskarValidation().AddGeneratedPipelineHandlers();

      await using (var provider = defaultServices.BuildServiceProvider())
      await using (var scope = provider.CreateAsyncScope())
      {
         var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
         var res = await dispatcher.SendAsync(new WarningOnlyPipelineCommand("hi", null), new InMemoryTransportContext());
         await Assert.That(res.IsSuccess).IsTrue();
      }

      var strictServices = new ServiceCollection();
      strictServices.AddSingleton(new ShipmentCounter());
      strictServices.AddBeskarValidation().AddGeneratedValidators();
      strictServices
         .AddBeskarPipelines()
         .UseBeskarValidation(static opts =>
         {
            opts.TreatWarningsAsErrors = true;
            opts.RuleSet = "Strict";
            opts.IncludeAttemptedValues = true;
         })
         .AddGeneratedPipelineHandlers();

      await using (var provider = strictServices.BuildServiceProvider())
      await using (var scope = provider.CreateAsyncScope())
      {
         var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
         var stage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<WarningOnlyPipelineCommand, PipelineResult<string>>>();
         var context = dispatcher.RentContext(new InMemoryTransportContext());

         try
         {
            var next = new StubPipelineNext<WarningOnlyPipelineCommand, PipelineResult<string>>((_, _, _) =>
               ValueTask.FromResult(PipelineResult<string>.Ok("ok")));

            var res = await stage.ExecuteAsync(new WarningOnlyPipelineCommand("hi", null), context, next, CancellationToken.None);
            await Assert.That(res.IsFailure).IsTrue();
            await Assert.That(context.TryGetValidationFailure(out var failure)).IsTrue();
            await Assert.That(failure!.Count).IsEqualTo(2);
            await Assert.That(failure.WarningsPromotedToErrors).IsTrue();

            var shipStage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<CreateShipmentCommand, PipelineResult<Guid>>>();
            var shipNext = new StubPipelineNext<CreateShipmentCommand, PipelineResult<Guid>>((_, _, _) =>
               ValueTask.FromResult(PipelineResult<Guid>.Ok(Guid.NewGuid())));
            var shipRes = await shipStage.ExecuteAsync(
               new CreateShipmentCommand(new ShipmentId(Guid.NewGuid()), "bad-email", 10),
               context,
               shipNext,
               CancellationToken.None);

            await Assert.That(shipRes.IsFailure).IsTrue();
            await Assert.That(context.TryGetValidationFailure(out var shipFailure)).IsTrue();
            await Assert.That(shipFailure!.FirstError.AttemptedValue).IsEqualTo("bad-email");
         }
         finally
         {
            dispatcher.ReturnContext(context);
         }
      }
   }

   [Test]
   public async Task AsyncPipelineStageHonorsFailFastOverrideAndAbortsOnException()
   {
      var failFastServices = new ServiceCollection();
      failFastServices.AddSingleton(new ShipmentCounter());
      failFastServices.AddBeskarValidation().AddGeneratedValidators();
      failFastServices.AddBeskarPipelines().UseBeskarValidation().AddGeneratedPipelineHandlers();

      await using (var provider = failFastServices.BuildServiceProvider())
      await using (var scope = provider.CreateAsyncScope())
      {
         var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
         var cmd = new ThrowingAsyncPipelineCommand();
         var res = await dispatcher.SendAsync(cmd, new InMemoryTransportContext());

         await Assert.That(res.IsFailure).IsTrue();
         await Assert.That(cmd.AsyncChecksRun).IsEqualTo(1);

         var stage = scope.ServiceProvider.GetRequiredService<BeskarAsyncValidationStage<ThrowingAsyncPipelineCommand, PipelineResult<string>>>();
         var ctx = dispatcher.RentContext(new InMemoryTransportContext());

         try
         {
            var next = new StubPipelineNext<ThrowingAsyncPipelineCommand, PipelineResult<string>>((_, _, _) =>
               ValueTask.FromResult(PipelineResult<string>.Ok("ok")));
            var throwingCmd = new ThrowingAsyncPipelineCommand { ShouldThrow = true };

            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
               await stage.ExecuteAsync(throwingCmd, ctx, next, CancellationToken.None));
         }
         finally
         {
            dispatcher.ReturnContext(ctx);
         }
      }

      var collectAllServices = new ServiceCollection();
      collectAllServices.AddSingleton(new ShipmentCounter());
      collectAllServices.AddBeskarValidation().AddGeneratedValidators();
      collectAllServices
         .AddBeskarPipelines()
         .UseBeskarValidation(static opts => opts.FailureMode = ValidationFailureMode.CollectAll)
         .AddGeneratedPipelineHandlers();

      await using (var provider = collectAllServices.BuildServiceProvider())
      await using (var scope = provider.CreateAsyncScope())
      {
         var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
         var cmd = new ThrowingAsyncPipelineCommand();
         var res = await dispatcher.SendAsync(cmd, new InMemoryTransportContext());

         await Assert.That(res.IsFailure).IsTrue();
         await Assert.That(cmd.AsyncChecksRun).IsEqualTo(2);
         await Assert.That(res.Error.Message).Contains("First async error.");
         await Assert.That(res.Error.Message).Contains("Second async error.");
      }
   }

   [Test]
   public async Task ThrowingObserverIsShieldedAcrossNullAndAsyncFailuresAndContextGuardsNull()
   {
      PipelineContext? nullContext = null;
      Assert.Throws<ArgumentNullException>(() => nullContext!.TryGetValidationFailure(out _));

      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["de"] = new Dictionary<string, string>
         {
            ["user.duplicate"] = "DE Benutzer existiert bereits.",
            [ValidationErrorCodes.Email] = "DE ungueltige E-Mail."
         }
      });

      var services = new ServiceCollection();
      services.AddSingleton(new ShipmentCounter());
      services
         .AddBeskarValidation()
         .UseLocalizer(localizer)
         .UseObserver(new PipelineThrowingObserver())
         .AddGeneratedValidators();

      services
         .AddBeskarPipelines()
         .UseBeskarValidation()
         .AddGeneratedPipelineHandlers();

      await using var provider = services.BuildServiceProvider();
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      var syncStage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<CreateShipmentCommand, PipelineResult<Guid>>>();
      var asyncStage = scope.ServiceProvider.GetRequiredService<BeskarAsyncValidationStage<AsyncUniqueUserCommand, PipelineResult<string>>>();

      var context = dispatcher.RentContext(new InMemoryTransportContext());
      context.Language = "de";

      try
      {
         var syncNext = new StubPipelineNext<CreateShipmentCommand, PipelineResult<Guid>>((_, _, _) =>
            ValueTask.FromResult(PipelineResult<Guid>.Ok(Guid.NewGuid())));

         var nullSync = await syncStage.ExecuteAsync(null!, context, syncNext, CancellationToken.None);
         await Assert.That(nullSync.IsFailure).IsTrue();

         var locSync = await syncStage.ExecuteAsync(
            new CreateShipmentCommand(new ShipmentId(Guid.NewGuid()), "bad", 1),
            context,
            syncNext,
            CancellationToken.None);
         await Assert.That(locSync.IsFailure).IsTrue();
         await Assert.That(locSync.Error.Message).Contains("DE ungueltige E-Mail.");

         var asyncNext = new StubPipelineNext<AsyncUniqueUserCommand, PipelineResult<string>>((_, _, _) =>
            ValueTask.FromResult(PipelineResult<string>.Ok("ok")));

         var nullAsync = await asyncStage.ExecuteAsync(null!, context, asyncNext, CancellationToken.None);
         await Assert.That(nullAsync.IsFailure).IsTrue();

         var locAsync = await asyncStage.ExecuteAsync(
            new AsyncUniqueUserCommand("duplicate@beskar.dev"),
            context,
            asyncNext,
            CancellationToken.None);
         await Assert.That(locAsync.IsFailure).IsTrue();
         await Assert.That(locAsync.Error.Message).Contains("DE Benutzer existiert bereits.");
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }
}
