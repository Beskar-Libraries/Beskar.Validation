using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Engine;

/// <summary>
/// Closed-generic, zero-reflection validator delegating directly to <see cref="IStaticValidatable{TSelf}.Validate"/> without boxing structs.
/// </summary>
public sealed class StaticValidator<T> : IValidator<T>
   where T : IStaticValidatable<T>
{
   private static readonly string ModelName = typeof(T).Name;

   private readonly ValidationOptions _defaultOptions;
   private readonly IValidationLocalizer? _localizer;
   private readonly IValidationObserver? _observer;

   /// <summary>Initializes a new <see cref="StaticValidator{T}"/>.</summary>
   public StaticValidator(
      IValidationLocalizer? localizer = null,
      IValidationObserver? observer = null,
      ValidationOptions? defaultOptions = null)
   {
      _localizer = localizer;
      _observer = observer;
      _defaultOptions = defaultOptions ?? ValidationOptions.Default;
   }

   /// <inheritdoc />
   public ValidationFailureMode DefaultFailureMode => T.DefaultFailureMode;

   /// <inheritdoc />
   public void Validate(in T instance, ref ValidationContext context)
   {
      if (instance is null)
      {
         context.AddError(string.Empty, ValidationErrorCodes.NullInstance, "The validated instance cannot be null.");
         return;
      }

      T.Validate(in instance, ref context);
   }

   /// <inheritdoc />
   public PooledValidationResult Validate(in T instance, in ValidationOptions options = default)
   {
      var effectiveOptions = ValidationOptionsMerger.Merge<T>(in _defaultOptions, in options);
      var context = new ValidationContext(in effectiveOptions, _localizer);

      try
      {
         Validate(in instance, ref context);
         var result = context.Complete();

         if (result.IsInvalid)
         {
            NotifyObserver(in result);
         }

         return result;
      }
      catch
      {
         context.Abort();
         throw;
      }
   }

   /// <inheritdoc />
   public bool IsValid(in T instance, in ValidationOptions options = default)
   {
      var effectiveOptions = ValidationOptionsMerger.Merge<T>(in _defaultOptions, in options);
      var context = new ValidationContext(in effectiveOptions, _localizer, discardErrors: true);

      Validate(in instance, ref context);
      return !context.HasErrors;
   }

   /// <inheritdoc />
   public Result<T, ValidationFailure> ValidateToResult(T instance, in ValidationOptions options = default)
   {
      using var result = Validate(in instance, in options);
      return result.ToResult(instance);
   }

   /// <inheritdoc />
   public VoidResult<ValidationFailure> ValidateToVoidResult(in T instance, in ValidationOptions options = default)
   {
      using var result = Validate(in instance, in options);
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
