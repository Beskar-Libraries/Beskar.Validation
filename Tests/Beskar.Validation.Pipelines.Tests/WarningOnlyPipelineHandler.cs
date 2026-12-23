using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class WarningOnlyPipelineHandler : ICommandHandler<WarningOnlyPipelineCommand, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      WarningOnlyPipelineCommand command,
      PipelineContext context,
      CancellationToken ct)
      => ValueTask.FromResult(PipelineResult<string>.Ok(command.Note));
}
