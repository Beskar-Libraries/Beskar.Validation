using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Asynchronous domain validator for <typeparamref name="T"/> combining synchronous generated rules with async checks.
/// </summary>
public interface IAsyncValidator<T>
{
   /// <summary>Validates <paramref name="instance"/> asynchronously into <paramref name="context"/>.</summary>
   public ValueTask ValidateAsync(T instance, AsyncValidationContext context, CancellationToken ct = default);

   /// <summary>Validates <paramref name="instance"/> asynchronously and returns a pooled result.</summary>
   public ValueTask<PooledValidationResult> ValidateAsync(T instance, ValidationOptions options = default, CancellationToken ct = default);

   /// <summary>Validates <paramref name="instance"/> asynchronously and returns a <see cref="Result{TSuccess, TError}"/>.</summary>
   public ValueTask<Result<T, ValidationFailure>> ValidateToResultAsync(T instance, ValidationOptions options = default, CancellationToken ct = default);

   /// <summary>Validates <paramref name="instance"/> asynchronously and returns a <see cref="VoidResult{TError}"/>.</summary>
   public ValueTask<VoidResult<ValidationFailure>> ValidateToVoidResultAsync(T instance, ValidationOptions options = default, CancellationToken ct = default);
}
