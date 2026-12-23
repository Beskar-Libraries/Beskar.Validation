using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

internal readonly struct StubPipelineNext<TRequest, TResponse>(Func<TRequest, PipelineContext, CancellationToken, ValueTask<TResponse>> callback)
   : IPipelineNext<TRequest, TResponse>
{
   public ValueTask<TResponse> InvokeAsync(TRequest request, PipelineContext context, CancellationToken ct)
      => callback(request, context, ct);
}
