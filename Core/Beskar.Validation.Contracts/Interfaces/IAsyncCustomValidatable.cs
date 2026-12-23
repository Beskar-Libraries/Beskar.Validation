using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Asynchronous custom validation hook for IO-backed domain checks (such as uniqueness or external invariants).
/// </summary>
public interface IAsyncCustomValidatable
{
   /// <summary>Performs asynchronous domain validation into <paramref name="context"/>.</summary>
   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default);
}
