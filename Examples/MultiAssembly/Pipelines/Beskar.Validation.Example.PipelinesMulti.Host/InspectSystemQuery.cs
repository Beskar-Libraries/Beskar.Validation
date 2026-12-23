using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Example.PipelinesMulti.Host;

[Validate]
public sealed partial record InspectSystemQuery(
   [Required, Slug, Length(2, 32)] string Region)
   : IQuery<PipelineResult<string>>;
