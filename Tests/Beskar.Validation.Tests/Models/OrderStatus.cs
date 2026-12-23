using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Tests.Models;

[FastEnum]
public enum OrderStatus
{
   Unknown = 0,
   Draft = 1,
   Submitted = 2,
   Shipped = 3
}
