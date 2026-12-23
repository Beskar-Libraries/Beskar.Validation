using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.AspNetCore.Tests;

[Validate]
public sealed partial class ThrowingAsyncDto : IAsyncCustomValidatable
{
   [Required]
   public string Name { get; init; } = "Valid";

   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default)
   {
      context.AddError(nameof(Name), "temp.err", "Temp error before throw.");
      throw new InvalidOperationException("Async validator boom");
   }
}
