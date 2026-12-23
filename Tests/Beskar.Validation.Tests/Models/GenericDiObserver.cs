using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

public sealed class GenericDiObserver : IValidationObserver
{
   public int Count { get; private set; }

   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated)
      => Count++;
}
