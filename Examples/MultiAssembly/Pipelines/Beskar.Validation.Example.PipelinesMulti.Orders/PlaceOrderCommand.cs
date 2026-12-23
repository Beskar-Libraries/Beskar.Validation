using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Commerce.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Commerce.Orders;

[Validate]
public sealed partial record PlaceOrderCommand(
   [ValidTypeSafeId] OrderId OrderId,
   [Required, Email] string CustomerEmail,
   [Required] MoneyAmount Total,
   [MinLength(1), ItemNotEmpty, UniqueItems(IgnoreCase = true)] string[] Skus)
   : ICommand<PipelineResult<string>>, IAsyncCustomValidatable
{
   public async ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct)
   {
      var checker = context.Services?.GetService<IBlockedCustomerChecker>();

      if (checker is not null && await checker.IsBlockedAsync(CustomerEmail, ct).ConfigureAwait(false))
      {
         context.AddError(nameof(CustomerEmail), "validation.customer.blocked", "Customer account is blocked from placing orders.");
      }
   }
}
