using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Example.Core;

[Validate]
public sealed partial record CreateAccountCommand(
   [ValidTypeSafeId] CustomerId CustomerId,
   [Required, Email] string Email,
   [DefinedEnum(DisallowZero = true)] AccountTier Tier,
   [Required] ShippingAddress Address,
   [ItemNotEmpty, ItemLength(2, 20), UniqueItems(IgnoreCase = true)] string[] Tags);
