using Beskar.Pipelines;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Pipelines.DependencyInjection;
using Beskar.Pipelines.Transports;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization;
using Beskar.Validation.Pipelines.DependencyInjection;
using Beskar.Validation.Pipelines.Stages;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class PipelineAuditEdgeTests
{
   [Test]
   public async Task SyncValidationStageHonorsPreCancelledToken()
   {
      var services = new ServiceCollection();
      services.AddSingleton(new ShipmentCounter());
      services.AddBeskarValidation().AddGeneratedValidators();
      services.AddBeskarPipelines().UseBeskarValidation().AddGeneratedPipelineHandlers();

      await using var provider = services.BuildServiceProvider();
      await using var scope = provider.CreateAsyncScope();
      var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      var stage = scope.ServiceProvider.GetRequiredService<BeskarValidationStage<CreateShipmentCommand, PipelineResult<Guid>>>();

      using var cts = new CancellationTokenSource();
      cts.Cancel();

      var context = dispatcher.RentContext(new InMemoryTransportContext());
      var nextCalled = 0;

      try
      {
         var next = new StubPipelineNext<CreateShipmentCommand, PipelineResult<Guid>>((_, _, _) =>
         {
            nextCalled++;
            return ValueTask.FromResult(PipelineResult<Guid>.Ok(Guid.NewGuid()));
         });

         var cmd = new CreateShipmentCommand(new ShipmentId(Guid.NewGuid()), "ship@beskar.dev", 10);

         await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await stage.ExecuteAsync(cmd, context, next, cts.Token));
         await Assert.That(nextCalled).IsEqualTo(0);
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }

   [Test]
   public async Task NullPipelineRequestLocalizesErrorAndNotifiesObserver()
   {
      var observer = new PipelineRecordingObserver();
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["de"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.NullInstance] = "DE Anfrage darf nicht null sein."
         }
      });

      var services = new ServiceCollection();
      services.AddSingleton(new ShipmentCounter());
      services
         .AddBeskarValidation()
         .UseLocalizer(localizer)
         .UseObserver(observer)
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

         var syncResult = await syncStage.ExecuteAsync(null!, context, syncNext, CancellationToken.None);

         await Assert.That(syncResult.IsFailure).IsTrue();
         await Assert.That(syncResult.Error.Message).IsEqualTo("DE Anfrage darf nicht null sein.");
         await Assert.That(observer.CallCount).IsEqualTo(1);
         await Assert.That(observer.LastFirstCode).IsEqualTo(ValidationErrorCodes.NullInstance);

         var asyncNext = new StubPipelineNext<AsyncUniqueUserCommand, PipelineResult<string>>((_, _, _) =>
            ValueTask.FromResult(PipelineResult<string>.Ok("ok")));

         var asyncResult = await asyncStage.ExecuteAsync(null!, context, asyncNext, CancellationToken.None);

         await Assert.That(asyncResult.IsFailure).IsTrue();
         await Assert.That(asyncResult.Error.Message).IsEqualTo("DE Anfrage darf nicht null sein.");
         await Assert.That(observer.CallCount).IsEqualTo(2);
      }
      finally
      {
         dispatcher.ReturnContext(context);
      }
   }
}
