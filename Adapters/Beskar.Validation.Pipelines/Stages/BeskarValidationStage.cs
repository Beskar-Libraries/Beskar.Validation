using Beskar.Pipelines.Contracts.Attributes;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Pipelines.Options;

namespace Beskar.Validation.Pipelines.Stages;

/// <summary>
/// Compile-time conditional pre-handler validation stage executing <see cref="IValidator{T}"/> or <see cref="IBeskarValidatable"/> at order 315 with zero allocations on the valid path.
/// </summary>
[PipelineStage(315, RequiresAttribute = typeof(ValidateAttribute), OnlyWhenFailureFactory = true)]
public sealed class BeskarValidationStage<TRequest, TResponse> : IPipelineStage<TRequest, TResponse>
   where TResponse : IPipelineFailureFactory<TResponse>
{
   private static readonly string ModelName = typeof(TRequest).Name;

   private readonly PipelineValidationOptions _options;
   private readonly IValidator<TRequest>? _validator;
   private readonly IValidationLocalizer? _localizer;
   private readonly IValidationObserver? _observer;
   private readonly TimeProvider _timeProvider;

   /// <summary>Initializes a new <see cref="BeskarValidationStage{TRequest, TResponse}"/>.</summary>
   public BeskarValidationStage(
      PipelineValidationOptions? options = null,
      IValidator<TRequest>? validator = null,
      IValidationLocalizer? localizer = null,
      IValidationObserver? observer = null,
      TimeProvider? timeProvider = null)
   {
      _options = options ?? new PipelineValidationOptions();
      _validator = validator;
      _localizer = localizer;
      _observer = observer;
      _timeProvider = timeProvider ?? TimeProvider.System;
   }

   /// <inheritdoc />
   public ValueTask<TResponse> ExecuteAsync<TNext>(
      TRequest request,
      PipelineContext context,
      TNext next,
      CancellationToken ct)
      where TNext : struct, IPipelineNext<TRequest, TResponse>
   {
      ct.ThrowIfCancellationRequested();

      if (request is null)
      {
         return ValueTask.FromResult(ValidationStageFailureHelper.CreateNullRequestFailure<TResponse>(
            ModelName,
            context,
            _options,
            _localizer,
            _observer));
      }

      var effectiveFailureMode = _options.FailureMode
         ?? (_validator is not null
            ? _validator.DefaultFailureMode
            : request is IBeskarValidatable validatableForMode
               ? validatableForMode.GetDefaultFailureMode()
               : ValidationFailureMode.CollectAll);

      var validationOptions = new ValidationOptions
      {
         FailureMode = effectiveFailureMode,
         MaxErrors = _options.MaxErrors,
         MaxDepth = _options.MaxDepth,
         RuleSet = _options.RuleSet,
         Language = context.Language,
         TimeProvider = _timeProvider,
         IncludeAttemptedValues = _options.IncludeAttemptedValues,
         TreatWarningsAsErrors = _options.TreatWarningsAsErrors
      };

      var validationContext = new ValidationContext(in validationOptions, _localizer);
      PooledValidationResult result;

      try
      {
         if (_validator is not null)
         {
            _validator.Validate(in request, ref validationContext);
         }
         else if (request is IBeskarValidatable validatable)
         {
            validatable.Validate(ref validationContext);
         }

         result = validationContext.Complete();
      }
      catch
      {
         validationContext.Abort();
         throw;
      }

      if (result.IsValid)
      {
         result.Dispose();
         return next.InvokeAsync(request, context, ct);
      }

      try
      {
         return ValueTask.FromResult(ValidationStageFailureHelper.HandleFailure<TResponse>(
            ModelName,
            in result,
            context,
            _options,
            _observer));
      }
      finally
      {
         result.Dispose();
      }
   }
}
