using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public abstract partial class BaseDocumentModel
{
   [Required, Length(3, 50)]
   public string Title { get; init; } = string.Empty;
}
