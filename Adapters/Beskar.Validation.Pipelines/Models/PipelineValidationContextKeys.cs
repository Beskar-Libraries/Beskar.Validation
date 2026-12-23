namespace Beskar.Validation.Pipelines.Models;

/// <summary>
/// Keys used to store structured validation artifacts inside <c>PipelineContext</c> items.
/// </summary>
public static class PipelineValidationContextKeys
{
   /// <summary>Key storing the immutable <c>ValidationFailure</c> recorded when pipeline validation short-circuits.</summary>
   public const string ValidationFailure = "beskar.validation.failure";
}
