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
      string modelName,
      PipelineContext context,
      PipelineValidationOptions options,
      IValidationLocalizer? localizer,
      IValidationObserver? observer)
      where TResponse : IPipelineFailureFactory<TResponse>
   {
      context.SuppressRetry = true;

      const string defaultMessage = "The validated request cannot be null.";
      var message = defaultMessage;

      if (localizer is not null)
      {
         var args = default(ValidationMessageArgs);
         message = localizer.Format(
            context.Language ?? string.Empty,
            ValidationErrorCodes.NullInstance,
            defaultMessage,
            in args) ?? defaultMessage;
      }

      var nullError = new ValidationError(string.Empty, ValidationErrorCodes.NullInstance, message);
      var failure = new ValidationFailure(in nullError);

      NotifyObserver(observer, modelName, failure.AsSpan(), failure.IsTruncated);

      if (options.StoreFailureInContext)
      {
         context.SetItem(PipelineValidationContextKeys.ValidationFailure, failure);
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
      NotifyObserver(observer, modelName, result.Errors, result.IsTruncated);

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

   private static void NotifyObserver(
      IValidationObserver? observer,
      string modelName,
      ReadOnlySpan<ValidationError> errors,
      bool isTruncated)
   {
      if (observer is null)
      {
         return;
      }

      try
      {
         observer.OnValidationFailed(modelName, errors, isTruncated);
      }
      catch
      {
         // ignored
      }
   }
}
