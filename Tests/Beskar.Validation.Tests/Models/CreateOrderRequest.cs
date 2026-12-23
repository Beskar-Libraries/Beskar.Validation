using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record CreateOrderRequest(
   [ValidTypeSafeId] OrderId OrderId,
   [ValidTypeSafeId(RequirePositive = true), Range(1, 10000)] TenantId TenantId,
   [Required, Email] string CustomerEmail,
   [DefinedEnum(DisallowZero = true)] OrderStatus Status,
   [DefinedEnum] StandardColor AccentColor,
   [DefinedEnum(DisallowZero = true)] PermissionFlags Permissions,
   [Required] AddressModel ShippingAddress,
   [NotEmpty, MaxLength(20), ValidateEach(DisallowNullItems = true), UniqueItems(KeyProperty = nameof(OrderLineModel.Sku), IgnoreCase = true)] List<OrderLineModel> Lines,
   [NonNegative] decimal Discount) : ICustomValidatable
{
   public void ValidateCustom(ref ValidationContext context)
   {
      if (Lines is null)
      {
         return;
      }

      decimal total = 0m;

      for (var i = 0; i < Lines.Count; i++)
      {
         var line = Lines[i];

         if (line is not null)
         {
            total += line.Quantity * line.UnitPrice;
         }
      }

      if (Discount > total)
      {
         context.AddError(nameof(Discount), "order.discount_exceeds_total", "Discount cannot exceed order total.");
      }
   }
}
