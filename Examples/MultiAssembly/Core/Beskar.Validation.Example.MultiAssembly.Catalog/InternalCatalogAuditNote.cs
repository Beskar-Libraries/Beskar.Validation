using Beskar.Validation.Contracts.Attributes;

namespace Catalog.Module;

[Validate]
internal sealed partial record InternalCatalogAuditNote(
   [Required, Length(4, 120)] string Reason);
