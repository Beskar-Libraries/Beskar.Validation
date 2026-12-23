using Beskar.Validation.Contracts.Attributes;
using Shared.Domain;

namespace Catalog.Module;

[Validate]
public sealed partial class CreateCatalogItemRequest : AuditableRequest
{
   [ValidTypeSafeId]
   public MerchantId MerchantId { get; init; }

   [Required, Slug, Length(3, 40)]
   public required string Sku { get; init; }

   [DefinedEnum(DisallowZero = true)]
   public ListingStatus Status { get; init; }

   [Range("0.01", "999999.99"), PrecisionScale(8, 2)]
   public decimal UnitPrice { get; init; }

   [Required]
   public required PostalAddress WarehouseAddress { get; init; }
}
