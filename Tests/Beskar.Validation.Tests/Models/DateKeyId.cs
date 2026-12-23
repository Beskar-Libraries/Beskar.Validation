using Beskar.Memory.Code.TypeIdGenerator.Attributes;

namespace Beskar.Validation.Tests.Models;

[TypeSafeId]
public readonly partial record struct DateKeyId(DateOnly Value)
{
   public static DateKeyId Empty => default;
}
