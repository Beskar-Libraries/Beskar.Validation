using Beskar.Validation.Contracts.Attributes;

namespace Shared.Domain;

[Validate]
public abstract partial class AuditableRequest
{
   [Required, Length(3, 64), NoWhitespace]
   public required string CorrelationId { get; init; }
}
