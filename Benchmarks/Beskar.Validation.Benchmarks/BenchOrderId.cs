using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Beskar.Validation.Benchmarks;

[TypeSafeId]
public readonly partial record struct BenchOrderId(Guid Value);
