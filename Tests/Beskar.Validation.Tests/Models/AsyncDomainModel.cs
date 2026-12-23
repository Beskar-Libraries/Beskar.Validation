using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record AsyncDomainModel(
   [Required, Email] string Email) : IAsyncCustomValidatable
{
   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default)
   {
      if (string.Equals(Email, "taken@beskar.dev", StringComparison.OrdinalIgnoreCase))
      {
         context.AddError(nameof(Email), "user.email_taken", "Email is already registered.");
      }

      return ValueTask.CompletedTask;
   }
}
