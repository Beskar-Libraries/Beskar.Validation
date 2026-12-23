using Beskar.Pipelines.Contracts.Attributes;
using Beskar.Validation.Pipelines.Stages;

[assembly: ExportPipelineStage(typeof(BeskarValidationStage<,>))]
[assembly: ExportPipelineStage(typeof(BeskarAsyncValidationStage<,>))]
