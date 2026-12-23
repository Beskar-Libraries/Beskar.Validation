using Beskar.Pipelines.Contracts.Attributes;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Pipelines.Options;

namespace Beskar.Validation.Pipelines.Stages;

/// <summary>
/// Compile-time conditional asynchronous domain validation stage executing <see cref="IAsyncCustomValidatable"/> at order 316.
/// </summary>
[PipelineStage(316, RequiresInterface = typeof(IAsyncCustomValidatable), OnlyWhenFailureFactory = true)]
public sealed class BeskarAsyncValidationStage<TRequest, TResponse> : IPipelineStage<TRequest, TResponse>
   where TRequest : IAsyncCustomValidatable
   where TResponse : IPipelineFailureFactory<TResponse>
{
   private static readonly string ModelName = typeof(TRequest).Name;

   private readonly PipelineValidationOptions _options;
   private readonly IValidationLocalizer? _localizer;
   private readonly IValidationObserver? _observer;
   private readonly TimeProvider _timeProvider;

   /// <summary>Initializes a new <see cref="BeskarAsyncValidationStage{TRequest, TResponse}"/>.</summary>
   public BeskarAsyncValidationStage(
      PipelineValidationOptions? options = null,
      IValidationLocalizer? localizer = null,
      IValidationObserver? observer = null,
      TimeProvider? timeProvider = null)
   {
      _options = options ?? new PipelineValidationOptions();
      _localizer = localizer;
      _observer = observer;
      _timeProvider = timeProvider ?? TimeProvider.System;
   }

   /// <inheritdoc />
   public async ValueTask<TResponse> ExecuteAsync<TNext>(
      TRequest request,
      PipelineContext context,
      TNext next,
      CancellationToken ct)
      where TNext : struct, IPipelineNext<TRequest, TResponse>
   {
      ct.ThrowIfCancellationRequested();

      if (request is null)
      {
         return ValidationStageFailureHelper.CreateNullRequestFailure<TResponse>(
            ModelName,
            context,
            _options,
            _localizer,
            _observer);
      }

      var effectiveFailureMode = _options.FailureMode
         ?? (request is IBeskarValidatable validatableForMode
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

      var asyncContext = new AsyncValidationContext(in validationOptions, _localizer, context.RequestServices);
      PooledValidationResult result;

      try
      {
         await request.ValidateCustomAsync(asyncContext, ct).ConfigureAwait(false);
         result = asyncContext.Complete();
      }
      catch
      {
         asyncContext.Abort();
         throw;
      }

      if (result.IsValid)
      {
         result.Dispose();
         return await next.InvokeAsync(request, context, ct).ConfigureAwait(false);
      }

      try
      {
         return ValidationStageFailureHelper.HandleFailure<TResponse>(
            ModelName,
            in result,
            context,
            _options,
            _observer);
      }
      finally
      {
         result.Dispose();
      }
   }
}
