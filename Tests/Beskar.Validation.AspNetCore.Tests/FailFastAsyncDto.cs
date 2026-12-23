using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.AspNetCore.Tests;

[Validate(DefaultFailureMode = ValidationFailureMode.FailFast)]
public sealed partial class FailFastAsyncDto : IAsyncCustomValidatable
{
   public int AsyncErrorsAttempted { get; private set; }

   [Required]
   public string Name { get; init; } = string.Empty;

   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default)
   {
      AsyncErrorsAttempted++;
      context.AddError(nameof(Name), "async.first", "First async error.");

      if (!context.ShouldStop)
      {
         AsyncErrorsAttempted++;
         context.AddError(nameof(Name), "async.second", "Second async error.");
      }

      return ValueTask.CompletedTask;
   }
}
