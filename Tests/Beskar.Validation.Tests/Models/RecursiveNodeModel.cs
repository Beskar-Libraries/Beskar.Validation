using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class RecursiveNodeModel
{
   [Required]
   public string Name { get; set; } = "node";

   public RecursiveNodeModel? Child { get; set; }
}
