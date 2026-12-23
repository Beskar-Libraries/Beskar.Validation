using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class CreateShipmentHandler(ShipmentCounter counter)
   : ICommandHandler<CreateShipmentCommand, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      CreateShipmentCommand command,
      PipelineContext context,
      CancellationToken ct)
   {
      counter.Increment();
      return ValueTask.FromResult(PipelineResult<string>.Ok($"SHIP:{command.ShipmentId.Value:N}"));
   }
}
