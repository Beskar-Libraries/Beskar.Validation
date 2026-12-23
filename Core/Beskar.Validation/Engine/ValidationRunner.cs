using System.Diagnostics.CodeAnalysis;
using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Engine;

/// <summary>
/// Zero-allocation entry points for validating <see cref="IStaticValidatable{TSelf}"/> models without DI overhead.
/// </summary>
public static class ValidationRunner
{
   /// <summary>Validates <paramref name="instance"/> and returns a pooled result with zero allocations on the valid path.</summary>
   public static PooledValidationResult Validate<T>(
      in T instance,
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null)
      where T : IStaticValidatable<T>
   {
      var effectiveOptions = !options.HasExplicitFailureMode && T.DefaultFailureMode != ValidationFailureMode.CollectAll
         ? options with { FailureMode = T.DefaultFailureMode }
         : options;

      var context = new ValidationContext(in effectiveOptions, localizer);

      try
      {
         if (instance is null)
         {
            context.AddError(string.Empty, ValidationErrorCodes.NullInstance, "The validated instance cannot be null.");
         }
         else
         {
            T.Validate(in instance, ref context);
         }

         return context.Complete();
      }
      catch
      {
         context.Abort();
         throw;
      }
   }

   /// <summary>Evaluates validity with zero heap allocations on both valid and invalid paths.</summary>
   public static bool IsValid<T>(
      in T instance,
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null)
      where T : IStaticValidatable<T>
   {
      if (instance is null)
      {
         return false;
      }

      var context = new ValidationContext(in options, localizer, discardErrors: true);
      T.Validate(in instance, ref context);
      return !context.HasErrors;
   }

   /// <summary>Validates <paramref name="instance"/>, returning <see langword="true"/> when valid or outputting an immutable <see cref="ValidationFailure"/>.</summary>
   public static bool TryValidate<T>(
      in T instance,
      [NotNullWhen(false)] out ValidationFailure? failure,
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null)
      where T : IStaticValidatable<T>
   {
      using var result = Validate(in instance, in options, localizer);

      if (result.IsValid)
      {
         failure = null;
         return true;
      }

      failure = result.ToFailure();
      return false;
   }

   /// <summary>Validates <paramref name="instance"/> into a <see cref="Result{TSuccess, TError}"/> from <c>Beskar.Memory</c>.</summary>
   public static Result<T, ValidationFailure> ValidateToResult<T>(
      T instance,
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null)
      where T : IStaticValidatable<T>
   {
      using var result = Validate(in instance, in options, localizer);
      return result.ToResult(instance);
   }

   /// <summary>Validates <paramref name="instance"/> into a <see cref="VoidResult{TError}"/> from <c>Beskar.Memory</c>.</summary>
   public static VoidResult<ValidationFailure> ValidateToVoidResult<T>(
      in T instance,
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null)
      where T : IStaticValidatable<T>
   {
      using var result = Validate(in instance, in options, localizer);
      return result.ToVoidResult();
   }
}
