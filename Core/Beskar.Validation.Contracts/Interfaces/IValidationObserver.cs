using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Shielded telemetry and diagnostics observer notified when validation fails; exceptions thrown by observers are isolated.
/// </summary>
public interface IValidationObserver
{
   /// <summary>Invoked when validation of <paramref name="modelName"/> records blocking failures.</summary>
   public void OnValidationFailed(string modelName, ReadOnlySpan<ValidationError> errors, bool isTruncated);
}
