using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record OrderLineModel(
   [Required, Slug] string Sku,
   [Range(1, 500)] int Quantity,
   [Range("0.01", "99999.99"), PrecisionScale(7, 2), MultipleOf("0.01")] decimal UnitPrice);
