using Beskar.Pipelines;
using Beskar.Pipelines.Contracts.Enums;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Pipelines.DependencyInjection;
using Beskar.Pipelines.Transports;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Generated;
using Beskar.Validation.Pipelines.DependencyInjection;
using Beskar.Validation.Pipelines.Stages;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class PipelineValidationTests
{
   [Test]
   public async Task ValidCommandPassesThroughCompileTimeValidationStageToHandler()
   {
      var counter = new ShipmentCounter();
      await using var provider = BuildProvider(counter);
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var cmd = new CreateShipmentCommand(new ShipmentId(Guid.NewGuid()), "ship@beskar.dev", 25);
      var result = await dispatcher.SendAsync(cmd, new InMemoryTransportContext());

      await Assert.That(result.IsSuccess).IsTrue();
      await Assert.That(counter.Count).IsEqualTo(1);
   }

   [Test]
   public async Task InvalidCommandShortCircuitsBeforeHandlerRuns()
   {
      var counter = new ShipmentCounter();
      await using var provider = BuildProvider(counter);
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var cmd = new CreateShipmentCommand(ShipmentId.Empty, "not-an-email", 0);
      var result = await dispatcher.SendAsync(cmd, new InMemoryTransportContext());

      await Assert.That(result.IsFailure).IsTrue();
      await Assert.That(result.Error.Kind).IsEqualTo(PipelineErrorKind.Validation);
      await Assert.That(result.Error.Code).IsEqualTo(ValidationErrorCodes.TypeSafeIdEmpty);
      await Assert.That(result.Error.Message).Contains("RecipientEmail");
      await Assert.That(counter.Count).IsEqualTo(0);
   }

   [Test]
   public async Task StructCommandValidatesThroughCompiledStageWithoutBoxingErrors()
   {
      await using var provider = BuildProvider(new ShipmentCounter());
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var ok = await dispatcher.SendAsync(new StructPingCommand(21), new InMemoryTransportContext());
      await Assert.That(ok.IsSuccess).IsTrue();
      await Assert.That(ok.Value).IsEqualTo(42);

      var fail = await dispatcher.SendAsync(new StructPingCommand(0), new InMemoryTransportContext());
      await Assert.That(fail.IsFailure).IsTrue();
      await Assert.That(fail.Error.Code).IsEqualTo(ValidationErrorCodes.Range);
   }

   [Test]
   public async Task AsyncCustomValidationStageRunsAfterSyncStage()
   {
      await using var provider = BuildProvider(new ShipmentCounter());
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var syncFail = await dispatcher.SendAsync(new AsyncUniqueUserCommand("bad-email"), new InMemoryTransportContext());
      await Assert.That(syncFail.IsFailure).IsTrue();
      await Assert.That(syncFail.Error.Code).IsEqualTo(ValidationErrorCodes.Email);

      var asyncFail = await dispatcher.SendAsync(new AsyncUniqueUserCommand("duplicate@beskar.dev"), new InMemoryTransportContext());
      await Assert.That(asyncFail.IsFailure).IsTrue();
      await Assert.That(asyncFail.Error.Code).IsEqualTo("user.duplicate");

      var ok = await dispatcher.SendAsync(new AsyncUniqueUserCommand("fresh@beskar.dev"), new InMemoryTransportContext());
      await Assert.That(ok.IsSuccess).IsTrue();
      await Assert.That(ok.Value).IsEqualTo("fresh@beskar.dev");
   }

   [Test]
   public async Task WorksWithoutRegisteringIndividualValidatorsViaInterfaceFallback()
   {
      var counter = new ShipmentCounter();
      var services = new ServiceCollection();
      services.AddSingleton(counter);
      services
         .AddBeskarPipelines()
         .UseBeskarValidation()
         .AddGeneratedPipelineHandlers();

      await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });

      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var fail = await dispatcher.SendAsync(
         new CreateShipmentCommand(ShipmentId.Empty, "bad", 0),
         new InMemoryTransportContext());

      await Assert.That(fail.IsFailure).IsTrue();
      await Assert.That(counter.Count).IsEqualTo(0);
   }

   [Test]
   public async Task HonorsModelDefaultFailureModeWhenPipelineOptionsDoNotOverride()
   {
      await using var provider = BuildProvider(new ShipmentCounter());
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var result = await dispatcher.SendAsync(new FailFastPipelineCommand("", ""), new InMemoryTransportContext());

      await Assert.That(result.IsFailure).IsTrue();
      await Assert.That(result.Error.Message).Contains("First");
      await Assert.That(result.Error.Message.Contains("Second", StringComparison.Ordinal)).IsFalse();
   }

   [Test]
   public async Task PipelineOptionsFailureModeOverridesModelDefault()
   {
      var services = new ServiceCollection();
      services.AddSingleton(new ShipmentCounter());
      services
         .AddBeskarValidation()
         .AddGeneratedValidators();

      services
         .AddBeskarPipelines()
         .UseBeskarValidation(static opts => opts.FailureMode = ValidationFailureMode.CollectAll)
         .AddGeneratedPipelineHandlers();

      await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });

      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var result = await dispatcher.SendAsync(new FailFastPipelineCommand("", ""), new InMemoryTransportContext());

      await Assert.That(result.IsFailure).IsTrue();
      await Assert.That(result.Error.Message).Contains("First");
      await Assert.That(result.Error.Message).Contains("Second");
   }

   [Test]
   public async Task ThrowingObserverIsShieldedInsidePipelineValidationStage()
   {
      var services = new ServiceCollection();
      services.AddSingleton(new ShipmentCounter());
      services
         .AddBeskarValidation()
         .UseObserver(new PipelineThrowingObserver())
         .AddGeneratedValidators();

      services
         .AddBeskarPipelines()
         .UseBeskarValidation()
         .AddGeneratedPipelineHandlers();

      await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });

      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

      var result = await dispatcher.SendAsync(
         new CreateShipmentCommand(ShipmentId.Empty, "bad", 0),
         new InMemoryTransportContext());

      await Assert.That(result.IsFailure).IsTrue();
      await Assert.That(result.Error.Kind).IsEqualTo(PipelineErrorKind.Validation);
   }

   [Test]
   public async Task AsyncValidationStageHonorsPreCancelledToken()
   {
      await using var provider = BuildProvider(new ShipmentCounter());
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      var stage = scope.ServiceProvider.GetRequiredService<BeskarAsyncValidationStage<AsyncUniqueUserCommand, PipelineResult<string>>>();

      using var cts = new CancellationTokenSource();
      cts.Cancel();

      var context = dispatcher.RentContext(new InMemoryTransportContext());
      var nextCalled = 0;

      try
      {
         var next = new StubPipelineNext<AsyncUniqueUserCommand, PipelineResult<string>>((_, _, _) =>
         {
            nextCalled++;
            return ValueTask.FromResult(PipelineResult<string>.Ok("unexpected"));
         });

         await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await stage.ExecuteAsync(new AsyncUniqueUserCommand("fresh@beskar.dev"), context, next, cts.Token));
         await Assert.That(nextCalled).IsEqualTo(0);
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }

   [Test]
   public async Task PipelineContextTryGetValidationFailureCapturesStructuredFailure()
   {
      await using var provider = BuildProvider(new ShipmentCounter());
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      var stage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<CreateShipmentCommand, PipelineResult<Guid>>>();

      var context = dispatcher.RentContext(new InMemoryTransportContext());
      var nextCalled = 0;

      try
      {
         var next = new StubPipelineNext<CreateShipmentCommand, PipelineResult<Guid>>((_, _, _) =>
         {
            nextCalled++;
            return ValueTask.FromResult(PipelineResult<Guid>.Ok(Guid.NewGuid()));
         });

         var cmd = new CreateShipmentCommand(ShipmentId.Empty, "not-an-email", 0);
         var result = await stage.ExecuteAsync(cmd, context, next, CancellationToken.None);

         await Assert.That(result.IsFailure).IsTrue();
         await Assert.That(nextCalled).IsEqualTo(0);
         await Assert.That(context.SuppressRetry).IsTrue();

         var hasFailure = context.TryGetValidationFailure(out var failure);
         await Assert.That(hasFailure).IsTrue();
         await Assert.That(failure).IsNotNull();
         await Assert.That(failure!.Count).IsEqualTo(3);
         await Assert.That(failure.FirstError.Code).IsEqualTo(ValidationErrorCodes.TypeSafeIdEmpty);
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }

   [Test]
   public async Task ValidationStageRejectsNullRequestAndStoresFailureInContext()
   {
      await using var provider = BuildProvider(new ShipmentCounter());
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      var stage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<CreateShipmentCommand, PipelineResult<Guid>>>();

      var context = dispatcher.RentContext(new InMemoryTransportContext());

      try
      {
         var next = new StubPipelineNext<CreateShipmentCommand, PipelineResult<Guid>>((_, _, _) =>
            ValueTask.FromResult(PipelineResult<Guid>.Ok(Guid.NewGuid())));

         var result = await stage.ExecuteAsync(null!, context, next, CancellationToken.None);

         await Assert.That(result.IsFailure).IsTrue();
         await Assert.That(result.Error.Code).IsEqualTo(ValidationErrorCodes.NullInstance);
         await Assert.That(context.SuppressRetry).IsTrue();
         await Assert.That(context.TryGetValidationFailure(out var failure)).IsTrue();
         await Assert.That(failure!.FirstError.Code).IsEqualTo(ValidationErrorCodes.NullInstance);
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }

   private static ServiceProvider BuildProvider(ShipmentCounter counter)
   {
      var services = new ServiceCollection();
      services.AddSingleton(counter);
      services
         .AddBeskarValidation()
         .AddGeneratedValidators();

      services
         .AddBeskarPipelines()
         .UseBeskarValidation()
         .AddGeneratedPipelineHandlers();

      return services.BuildServiceProvider(new ServiceProviderOptions
      {
         ValidateScopes = true,
         ValidateOnBuild = true
      });
   }
}
