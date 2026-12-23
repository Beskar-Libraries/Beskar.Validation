using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.AspNetCore.Tests;

public sealed class AspNetRecordingObserver : IValidationObserver
{
   public int FailureCount { get; private set; }

   public string? LastModelName { get; private set; }

   public string? LastFirstErrorCode { get; private set; }

   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated)
   {
      FailureCount++;
      LastModelName = modelName;
      LastFirstErrorCode = errors.Length > 0 ? errors[0].Code : null;
   }
}
