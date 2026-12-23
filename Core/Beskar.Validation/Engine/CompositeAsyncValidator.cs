using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Engine;

/// <summary>
/// Asynchronous validator executing synchronous generated rules first and invoking <see cref="IAsyncCustomValidatable"/> when supported.
/// </summary>
public sealed class CompositeAsyncValidator<T> : IAsyncValidator<T>
   where T : IStaticValidatable<T>
{
   private static readonly string ModelName = typeof(T).Name;

   private readonly IValidator<T> _syncValidator;
   private readonly ValidationOptions _defaultOptions;
   private readonly IValidationLocalizer? _localizer;
   private readonly IValidationObserver? _observer;
   private readonly IServiceProvider? _services;

   /// <summary>Initializes a new <see cref="CompositeAsyncValidator{T}"/>.</summary>
   public CompositeAsyncValidator(
      IValidator<T> syncValidator,
      IValidationLocalizer? localizer = null,
      IValidationObserver? observer = null,
      IServiceProvider? services = null,
      ValidationOptions? defaultOptions = null)
   {
      ArgumentNullException.ThrowIfNull(syncValidator);

      _syncValidator = syncValidator;
      _localizer = localizer;
      _observer = observer;
      _services = services;
      _defaultOptions = defaultOptions ?? ValidationOptions.Default;
   }

   /// <inheritdoc />
   public async ValueTask ValidateAsync(T instance, AsyncValidationContext context, CancellationToken ct = default)
   {
      ArgumentNullException.ThrowIfNull(context);
      ct.ThrowIfCancellationRequested();

      if (instance is null)
      {
         context.AddError(string.Empty, ValidationErrorCodes.NullInstance, "The validated instance cannot be null.");
         return;
      }

      var syncOptions = context.Options;
      var syncContext = new ValidationContext(in syncOptions, _localizer);
      PooledValidationResult syncResult;

      try
      {
         _syncValidator.Validate(in instance, ref syncContext);
         syncResult = syncContext.Complete();
      }
      catch
      {
         syncContext.Abort();
         throw;
      }

      using (syncResult)
      {
         if (syncResult.Count > 0)
         {
            context.Import(in syncResult);
         }
      }

      if (context.ShouldStop)
      {
         return;
      }

      if (instance is IAsyncCustomValidatable asyncValidatable)
      {
         await asyncValidatable.ValidateCustomAsync(context, ct).ConfigureAwait(false);
      }
   }

   /// <inheritdoc />
   public async ValueTask<PooledValidationResult> ValidateAsync(
      T instance,
      ValidationOptions options = default,
      CancellationToken ct = default)
   {
      ct.ThrowIfCancellationRequested();

      if (instance is not IAsyncCustomValidatable)
      {
         return _syncValidator.Validate(in instance, in options);
      }

      var effectiveOptions = ValidationOptionsMerger.Merge<T>(in _defaultOptions, in options);
      var asyncContext = new AsyncValidationContext(in effectiveOptions, _localizer, _services);

      try
      {
         await ValidateAsync(instance, asyncContext, ct).ConfigureAwait(false);
         var result = asyncContext.Complete();

         if (result.IsInvalid)
         {
            NotifyObserver(in result);
         }

         return result;
      }
      catch
      {
         asyncContext.Abort();
         throw;
      }
   }

   /// <inheritdoc />
   public async ValueTask<Result<T, ValidationFailure>> ValidateToResultAsync(
      T instance,
      ValidationOptions options = default,
      CancellationToken ct = default)
   {
      using var result = await ValidateAsync(instance, options, ct).ConfigureAwait(false);
      return result.ToResult(instance);
   }

   /// <inheritdoc />
   public async ValueTask<VoidResult<ValidationFailure>> ValidateToVoidResultAsync(
      T instance,
      ValidationOptions options = default,
      CancellationToken ct = default)
   {
      using var result = await ValidateAsync(instance, options, ct).ConfigureAwait(false);
      return result.ToVoidResult();
   }

   private void NotifyObserver(in PooledValidationResult result)
   {
      if (_observer is null)
      {
         return;
      }

      try
      {
         _observer.OnValidationFailed(ModelName, result.Errors, result.IsTruncated);
      }
      catch
      {
         // ignored
      }
   }
}
