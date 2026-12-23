using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public partial class CustomValidatableBaseModel : ICustomValidatable
{
   public int CustomValidationCalls { get; private set; }

   [Required]
   public string BaseCode { get; init; } = "BASE";

   public virtual void ValidateCustom(ref ValidationContext context)
   {
      CustomValidationCalls++;
      context.AddError(nameof(BaseCode), "custom.base_check", "Base custom check failed.");
   }
}
