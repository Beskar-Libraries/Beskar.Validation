using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

public sealed class RecordingObserver : IValidationObserver
{
   public string? LastModelName { get; private set; }

   public int LastErrorCount { get; private set; }

   public int CallCount { get; private set; }

   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated)
   {
      CallCount++;
      LastModelName = modelName;
      LastErrorCount = errors.Length;
   }
}
