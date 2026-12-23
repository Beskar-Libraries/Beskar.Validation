using System.Globalization;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Commerce.Shared;

namespace Commerce.Orders;

internal sealed class OrdersEventHandler(CommerceEventLog log) : IEventHandler<OrderPlacedEvent>
{
   public ValueTask HandleAsync(OrderPlacedEvent @event, PipelineContext context, CancellationToken ct)
   {
      log.Record(string.Create(
         CultureInfo.InvariantCulture,
         $"[Commerce.Orders] Recorded order {@event.OrderId.Value:N} ({@event.Total.Value:F2} {@event.Total.Currency})"));

      return ValueTask.CompletedTask;
   }
}
