using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Injectable compile-time validator for <typeparamref name="T"/>.
/// </summary>
public interface IValidator<T>
{
   /// <summary>Model-level default failure mode declared via <c>[Validate(DefaultFailureMode = ...)]</c>.</summary>
   public ValidationFailureMode DefaultFailureMode => ValidationFailureMode.CollectAll;

   /// <summary>Validates <paramref name="instance"/> into an existing <see cref="ValidationContext"/>.</summary>
   public void Validate(in T instance, ref ValidationContext context);

   /// <summary>Validates <paramref name="instance"/> and returns a pooled result (zero heap allocations when valid).</summary>
   public PooledValidationResult Validate(in T instance, in ValidationOptions options = default);

   /// <summary>Checks whether <paramref name="instance"/> is valid with zero allocations on both valid and invalid paths.</summary>
   public bool IsValid(in T instance, in ValidationOptions options = default);

   /// <summary>Validates <paramref name="instance"/> and returns a <see cref="Result{TSuccess, TError}"/> from <c>Beskar.Memory</c>.</summary>
   public Result<T, ValidationFailure> ValidateToResult(T instance, in ValidationOptions options = default);

   /// <summary>Validates <paramref name="instance"/> and returns a <see cref="VoidResult{TError}"/> from <c>Beskar.Memory</c>.</summary>
   public VoidResult<ValidationFailure> ValidateToVoidResult(in T instance, in ValidationOptions options = default);
}
