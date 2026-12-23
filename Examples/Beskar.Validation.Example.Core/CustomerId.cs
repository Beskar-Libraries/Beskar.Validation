using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Beskar.Validation.Example.Core;

[TypeSafeId]
public readonly partial record struct CustomerId(Guid Value);
