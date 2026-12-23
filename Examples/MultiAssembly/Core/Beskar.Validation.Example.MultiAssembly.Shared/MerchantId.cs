using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Shared.Domain;

[TypeSafeId]
public readonly partial record struct MerchantId(Guid Value);
