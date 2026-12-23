using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Example.AspNetCore;

[Validate]
public sealed partial record PatchProductRequest
{
   [NotEmpty, Length(2, 100)]
   public Patch<string> Name { get; init; }

   [Length(0, 500)]
   public Patch<string?> Description { get; init; }

   [Range("0.01", "999999.99"), PrecisionScale(8, 2)]
   public Patch<decimal> Price { get; init; }
}
