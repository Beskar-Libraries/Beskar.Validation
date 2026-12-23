using System.Globalization;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Commerce.Shared;

namespace Commerce.Orders;

internal sealed class PlaceOrderHandler(IPipelineDispatcher dispatcher) : ICommandHandler<PlaceOrderCommand, PipelineResult<string>>
{
   public async ValueTask<PipelineResult<string>> HandleAsync(
      PlaceOrderCommand command,
      PipelineContext context,
      CancellationToken ct)
   {
      await dispatcher.PublishAsync(new OrderPlacedEvent(command.OrderId, command.Total), context, ct).ConfigureAwait(false);

      var receipt = string.Create(
         CultureInfo.InvariantCulture,
         $"ORDER:{command.OrderId.Value:N}:{command.Total.Value:F2}:{command.Total.Currency}");

      return PipelineResult<string>.Ok(receipt);
   }
}
