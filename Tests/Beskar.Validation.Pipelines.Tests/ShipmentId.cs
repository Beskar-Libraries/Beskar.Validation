using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Beskar.Validation.Pipelines.Tests;

[TypeSafeId]
public readonly partial record struct ShipmentId(Guid Value);
