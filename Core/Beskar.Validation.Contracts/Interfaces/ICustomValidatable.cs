using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Escape hatch for hand-written synchronous domain invariants invoked automatically after source-generated rules.
/// </summary>
public interface ICustomValidatable
{
   /// <summary>Appends custom domain validation findings to <paramref name="context"/>.</summary>
   public void ValidateCustom(ref ValidationContext context);
}
