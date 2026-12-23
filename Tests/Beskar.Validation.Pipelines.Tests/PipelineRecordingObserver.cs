using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

public sealed class PipelineRecordingObserver : IValidationObserver
{
   public int CallCount { get; private set; }

   public string? LastFirstCode { get; private set; }

   public bool LastWasTruncated { get; private set; }

   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated)
   {
      CallCount++;
      LastFirstCode = errors.Length > 0 ? errors[0].Code : null;
      LastWasTruncated = isTruncated;
   }
}
