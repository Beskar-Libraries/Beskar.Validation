using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class ItemRulesAndDictModel
{
   [ItemNotNull, ItemNotEmpty, ItemLength(2, 16), UniqueItems(IgnoreCase = true)]
   public string?[]? Tags { get; set; }

   [ItemEmail]
   public List<string>? Recipients { get; set; }

   [ItemRange(1, 100)]
   public int[]? Scores { get; set; }

   [ItemDefinedEnum(DisallowZero = true)]
   public OrderStatus[]? AllowedStatuses { get; set; }

   [ItemValidTypeSafeId]
   public ReadOnlyMemory<OrderId> OrderIds { get; set; }

   [ValidateEach(DisallowNullItems = true)]
   public Dictionary<string, AddressModel?>? NamedAddresses { get; set; }
}
