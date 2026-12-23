using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class ThrowingAsyncPipelineHandler : ICommandHandler<ThrowingAsyncPipelineCommand, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      ThrowingAsyncPipelineCommand command,
      PipelineContext context,
      CancellationToken ct)
      => ValueTask.FromResult(PipelineResult<string>.Ok("ok"));
}
