using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

public sealed class ThrowingObserver : IValidationObserver
{
   public int CallCount { get; private set; }

   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated)
   {
      CallCount++;
      throw new InvalidOperationException("Observer boom");
   }
}
