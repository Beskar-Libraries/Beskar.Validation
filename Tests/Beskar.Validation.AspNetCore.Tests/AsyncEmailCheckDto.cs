using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.AspNetCore.Tests;

[Validate]
public sealed partial record AsyncEmailCheckDto(
   [Required, Email] string Email) : IAsyncCustomValidatable
{
   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default)
   {
      if (Email.EndsWith("@blocked.test", StringComparison.OrdinalIgnoreCase))
      {
         context.AddError(nameof(Email), "email.blocked", "Domain is blocked.");
      }

      return ValueTask.CompletedTask;
   }
}
