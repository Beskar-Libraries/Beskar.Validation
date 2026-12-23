using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Catalog.Module;

[Validate]
public sealed partial record PatchCatalogItemRequest
{
   [NotEmpty, Length(2, 80)]
   public Patch<string> Title { get; init; }

   [Length(0, 300)]
   public Patch<string?> Summary { get; init; }

   [Range("0.01", "999999.99"), PrecisionScale(8, 2)]
   public Patch<decimal> UnitPrice { get; init; }
}
