using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Pipelines.Tests;

[Validate]
public sealed partial record CreateShipmentCommand(
   [ValidTypeSafeId] ShipmentId ShipmentId,
   [Required, Email] string RecipientEmail,
   [Range(1, 500)] int WeightKg)
   : ICommand<PipelineResult<string>>;
