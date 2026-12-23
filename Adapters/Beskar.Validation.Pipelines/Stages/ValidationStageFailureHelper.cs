using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Pipelines.Models;
using Beskar.Validation.Pipelines.Options;

namespace Beskar.Validation.Pipelines.Stages;

/// <summary>
/// Internal helper centralizing failure creation, observer shielding, and context capture for pipeline validation stages.
/// </summary>
internal static class ValidationStageFailureHelper
{
   /// <summary>Creates a short-circuited failure response for a <see langword="null"/> pipeline request.</summary>
   public static TResponse CreateNullRequestFailure<TResponse>(
      PipelineContext context,
      PipelineValidationOptions options)
      where TResponse : IPipelineFailureFactory<TResponse>
   {
      context.SuppressRetry = true;
      var nullError = new ValidationError(string.Empty, ValidationErrorCodes.NullInstance, "The validated request cannot be null.");

      if (options.StoreFailureInContext)
      {
         context.SetItem(PipelineValidationContextKeys.ValidationFailure, new ValidationFailure(in nullError));
      }

      var pipelineNullError = PipelineError.Validation(nullError.Code, nullError.Message);
      return TResponse.FromError(in pipelineNullError);
   }

   /// <summary>Notifies any observer, attaches the immutable failure snapshot to <paramref name="context"/>, and builds the failure response.</summary>
   public static TResponse HandleFailure<TResponse>(
      string modelName,
      in PooledValidationResult result,
      PipelineContext context,
      PipelineValidationOptions options,
      IValidationObserver? observer)
      where TResponse : IPipelineFailureFactory<TResponse>
   {
      context.SuppressRetry = true;

      if (observer is not null)
      {
         try
         {
            observer.OnValidationFailed(modelName, result.Errors, result.IsTruncated);
         }
         catch
         {
            // ignored
         }
      }

      var failure = result.ToFailure();

      if (options.StoreFailureInContext)
      {
         context.SetItem(PipelineValidationContextKeys.ValidationFailure, failure);
      }

      var first = failure.FirstError;
      var code = string.IsNullOrWhiteSpace(first.Code) ? "validation.failed" : first.Code;
      var message = options.FormatAllErrorsInMessage
         ? failure.FormatSummary()
         : first.Message;

      var pipelineError = PipelineError.Validation(code, message);
      return TResponse.FromError(in pipelineError);
   }
}
