using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class InvoiceDocumentModel : BaseDocumentModel
{
   [Positive]
   public decimal Amount { get; init; }
}
