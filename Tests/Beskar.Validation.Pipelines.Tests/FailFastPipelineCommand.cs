using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Pipelines.Tests;

[Validate(DefaultFailureMode = ValidationFailureMode.FailFast)]
public sealed partial record FailFastPipelineCommand(
   [Required] string First,
   [Required] string Second) : ICommand<PipelineResult<string>>;
