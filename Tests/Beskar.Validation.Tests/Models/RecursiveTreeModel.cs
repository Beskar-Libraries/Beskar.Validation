using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class RecursiveTreeModel
{
   [Required]
   public string Name { get; init; } = "node";

   public List<RecursiveTreeModel> Children { get; init; } = [];
}
