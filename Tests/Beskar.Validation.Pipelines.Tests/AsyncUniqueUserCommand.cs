using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

[Validate]
public sealed partial record AsyncUniqueUserCommand(
   [Required, Email] string Email)
   : ICommand<PipelineResult<string>>, IAsyncCustomValidatable
{
   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default)
   {
      if (string.Equals(Email, "duplicate@beskar.dev", StringComparison.OrdinalIgnoreCase))
      {
         context.AddError(nameof(Email), "user.duplicate", "Email already exists.");
      }

      return ValueTask.CompletedTask;
   }
}
