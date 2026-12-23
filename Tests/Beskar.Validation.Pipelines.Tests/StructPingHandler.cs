using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class StructPingHandler : ICommandHandler<StructPingCommand, PipelineResult<int>>
{
   public ValueTask<PipelineResult<int>> HandleAsync(
      StructPingCommand command,
      PipelineContext context,
      CancellationToken ct)
      => ValueTask.FromResult(PipelineResult<int>.Ok(command.Value * 2));
}
