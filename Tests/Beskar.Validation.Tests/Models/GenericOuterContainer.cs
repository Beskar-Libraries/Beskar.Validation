using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

public sealed partial class GenericOuterContainer<T>
{
   [Validate]
   public sealed partial class InnerValidatedModel
   {
      [Required]
      [MinLength(2)]
      public string Name { get; init; } = string.Empty;

      public T? Payload { get; init; }
   }
}
