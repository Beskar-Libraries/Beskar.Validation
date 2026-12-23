using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record PatchCustomerRequest
{
   [NotEmpty, Length(2, 60)]
   public Patch<string> DisplayName { get; init; }

   [Email]
   public Patch<string?> BackupEmail { get; init; }

   [Range(1, 120)]
   public Patch<int> Age { get; init; }

   [Range(1, 120)]
   public Patch<int?> OptionalAge { get; init; }

   [ValidTypeSafeId]
   public Patch<OrderId> PrimaryOrderId { get; init; }

   [Required]
   public Patch<TenantId> RequiredTenantId { get; init; }

   public Patch<AddressModel?> BillingAddress { get; init; }

   [MustBeSpecified, Length(2, 20)]
   public Optional<string?> Nickname { get; init; }

   [DisallowExplicitNull, Length(1, 30)]
   public Optional<string?> Tag { get; init; }

   [AllowExplicitNull]
   public Patch<string> ExplicitlyNullableNote { get; init; }
}
