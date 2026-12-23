using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

public partial class NestedContainer
{
   [Validate]
   public sealed partial record InnerValidatedDto(
      [Required, Length(2, 20)] string Code);
}
