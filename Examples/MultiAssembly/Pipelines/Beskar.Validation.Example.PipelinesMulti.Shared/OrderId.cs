using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Commerce.Shared;

[TypeSafeId]
public readonly partial record struct OrderId(Guid Value);
