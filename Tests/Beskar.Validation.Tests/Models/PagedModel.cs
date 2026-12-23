using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record PagedModel<T>(
   [Range(1, 1000)] int Page,
   [Range(1, 100)] int PageSize,
   [Required] T Payload);
