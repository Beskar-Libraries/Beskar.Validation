using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public readonly partial record struct StructCommandModel(
   [ValidTypeSafeId] OrderId Id,
   [Range(1, 1000)] int Quantity,
   [Required, Email] string Email);
