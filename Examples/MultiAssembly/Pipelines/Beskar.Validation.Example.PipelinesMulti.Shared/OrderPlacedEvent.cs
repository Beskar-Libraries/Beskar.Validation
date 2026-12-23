using Beskar.Pipelines.Contracts.Interfaces;

namespace Commerce.Shared;

public sealed record OrderPlacedEvent(OrderId OrderId, MoneyAmount Total) : IEvent;
