using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class FailFastPipelineHandler : ICommandHandler<FailFastPipelineCommand, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      FailFastPipelineCommand command,
      PipelineContext context,
      CancellationToken ct)
      => ValueTask.FromResult(PipelineResult<string>.Ok($"{command.First}:{command.Second}"));
}
