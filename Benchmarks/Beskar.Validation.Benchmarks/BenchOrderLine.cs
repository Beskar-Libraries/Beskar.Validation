using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Benchmarks;

[Validate]
public sealed partial record BenchOrderLine(
   [Required, Slug] string Sku,
   [Range(1, 500)] int Quantity,
   [Range("0.01", "99999.99"), PrecisionScale(7, 2)] decimal UnitPrice);
