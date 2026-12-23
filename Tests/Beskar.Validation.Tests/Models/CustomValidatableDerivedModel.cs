using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class CustomValidatableDerivedModel : CustomValidatableBaseModel
{
   [Required]
   public string DerivedCode { get; init; } = "DERIVED";
}
