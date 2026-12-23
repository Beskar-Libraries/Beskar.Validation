using System.Diagnostics.CodeAnalysis;
using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Engine;

/// <summary>
/// C# 14 extension methods enabling fluent zero-allocation validation directly on <see cref="IStaticValidatable{TSelf}"/> models.
/// </summary>
public static class ValidationModelExtensions
{
   extension<T>(T model) where T : IStaticValidatable<T>
   {
      /// <summary>Validates this model into a pooled result (zero allocations when valid).</summary>
      public PooledValidationResult Validate(
         in ValidationOptions options = default,
         IValidationLocalizer? localizer = null)
         => ValidationRunner.Validate(in model, in options, localizer);

      /// <summary>Returns <see langword="true"/> if this model is valid (zero allocations on both valid and invalid paths).</summary>
      public bool IsValid(
         in ValidationOptions options = default,
         IValidationLocalizer? localizer = null)
         => ValidationRunner.IsValid(in model, in options, localizer);

      /// <summary>Validates this model, returning <see langword="true"/> when valid or populating <paramref name="failure"/>.</summary>
      public bool TryValidate(
         [NotNullWhen(false)] out ValidationFailure? failure,
         in ValidationOptions options = default,
         IValidationLocalizer? localizer = null)
         => ValidationRunner.TryValidate(in model, out failure, in options, localizer);

      /// <summary>Validates this model and returns a <see cref="Result{TSuccess, TError}"/> from <c>Beskar.Memory</c>.</summary>
      public Result<T, ValidationFailure> ValidateToResult(
         in ValidationOptions options = default,
         IValidationLocalizer? localizer = null)
         => ValidationRunner.ValidateToResult(model, in options, localizer);

      /// <summary>Validates this model and returns a <see cref="VoidResult{TError}"/> from <c>Beskar.Memory</c>.</summary>
      public VoidResult<ValidationFailure> ValidateToVoidResult(
         in ValidationOptions options = default,
         IValidationLocalizer? localizer = null)
         => ValidationRunner.ValidateToVoidResult(in model, in options, localizer);
   }
}
