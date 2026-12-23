using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Zero-reflection validation contract automatically implemented on types annotated with <c>[Validate]</c>.
/// </summary>
public interface IBeskarValidatable
{
   /// <summary>Gets the model-level default failure mode declared via <c>[Validate(DefaultFailureMode = ...)]</c>.</summary>
   public ValidationFailureMode GetDefaultFailureMode()
      => ValidationFailureMode.CollectAll;

   /// <summary>Validates this instance into <paramref name="context"/> with zero heap allocations on the valid path.</summary>
   public void Validate(ref ValidationContext context);
}
