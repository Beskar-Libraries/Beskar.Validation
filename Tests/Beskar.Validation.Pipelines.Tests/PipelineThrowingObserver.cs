using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class PipelineThrowingObserver : IValidationObserver
{
   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated)
      => throw new InvalidOperationException("Observer boom");
}
