using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Example.PipelinesMulti.Host;

internal sealed class InspectSystemHandler : IQueryHandler<InspectSystemQuery, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      InspectSystemQuery query,
      PipelineContext context,
      CancellationToken ct)
      => ValueTask.FromResult(PipelineResult<string>.Ok($"Region '{query.Region}' healthy"));
}
