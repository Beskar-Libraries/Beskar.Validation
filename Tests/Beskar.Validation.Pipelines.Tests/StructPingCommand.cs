using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Pipelines.Tests;

[Validate]
public readonly partial record struct StructPingCommand(
   [Range(1, 100)] int Value)
   : ICommand<PipelineResult<int>>;
