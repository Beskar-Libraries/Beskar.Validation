using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Benchmarks;

public sealed class BenchOrderHandler : ICommandHandler<BenchOrderCommand, PipelineResult<int>>
{
   public ValueTask<PipelineResult<int>> HandleAsync(
      BenchOrderCommand command,
      PipelineContext context,
      CancellationToken ct)
      => ValueTask.FromResult(PipelineResult<int>.Ok(command.Lines.Length));
}
