using System.Globalization;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Commerce.Billing;

internal sealed class ChargeOrderHandler : ICommandHandler<ChargeOrderCommand, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      ChargeOrderCommand command,
      PipelineContext context,
      CancellationToken ct)
   {
      var receipt = string.Create(
         CultureInfo.InvariantCulture,
         $"INV:{command.OrderId.Value:N}:{command.Amount.Value:F2}:{command.Amount.Currency}");

      return ValueTask.FromResult(PipelineResult<string>.Ok(receipt));
   }
}
