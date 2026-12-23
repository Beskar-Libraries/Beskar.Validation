using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate(DefaultFailureMode = ValidationFailureMode.FailFastPerMember)]
public sealed partial class MemberFailFastAuditModel
{
   public int CustomCheckCalls { get; private set; }

   [MinLength(5)]
   [CustomRule(nameof(ValidateCodeCustom))]
   public string Code { get; init; } = string.Empty;

   [ValidateEach]
   [UniqueItems(KeyProperty = nameof(AddressModel.PostalCode))]
   public List<AddressModel> Addresses { get; init; } = [];

   private bool ValidateCodeCustom(string value)
   {
      CustomCheckCalls++;
      return value.StartsWith("BK", StringComparison.Ordinal);
   }
}
