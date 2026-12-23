using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class DerivedOverrideValidatedModel : PlainVirtualBaseModel, IExplicitAddressProvider
{
   [MinLength(4)]
   public override string Name { get; set; } = string.Empty;

   public Patch<OrderId> PrimaryOrderId { get; init; }

   public Patch<OrderId?> SecondaryOrderId { get; init; }

   AddressModel IExplicitAddressProvider.ExplicitAddress => new("X", "XX", "!");
}
