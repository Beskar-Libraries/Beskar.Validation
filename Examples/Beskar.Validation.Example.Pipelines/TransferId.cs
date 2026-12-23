using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Beskar.Validation.Example.Pipelines;

[TypeSafeId]
public readonly partial record struct TransferId(Guid Value);
