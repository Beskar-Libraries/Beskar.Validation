using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Pipelines.Tests;

[Validate]
public sealed partial record WarningOnlyPipelineCommand(
   [property: MinLength(5, Severity = ValidationSeverity.Warning, Code = "pipe.warn_note")] string Note,
   [property: Required(RuleSet = "Strict")] string? StrictToken)
   : ICommand<PipelineResult<string>>;
