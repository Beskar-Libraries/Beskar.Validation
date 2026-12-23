using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Benchmarks;

[FastEnum]
public enum BenchOrderStatus
{
   Unknown = 0,
   Pending = 1,
   Confirmed = 2,
   Shipped = 3
}
