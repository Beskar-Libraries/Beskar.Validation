using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Example.AspNetCore;

[Validate]
public sealed partial record CreateProductRequest(
   [Required, Slug, Length(3, 50)] string Sku,
   [Required, Length(2, 100)] string Name,
   [Range("0.01", "999999.99"), PrecisionScale(8, 2)] decimal Price);
