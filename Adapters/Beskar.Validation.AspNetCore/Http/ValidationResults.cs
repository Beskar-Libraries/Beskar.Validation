using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;

namespace Beskar.Validation.AspNetCore.Http;

/// <summary>
/// Factory methods creating NativeAOT-safe RFC 7807 / RFC 9457 Minimal API <see cref="IResult"/> responses.
/// </summary>
public static class ValidationResults
{
   /// <summary>Creates a Minimal API <see cref="IResult"/> from a <see cref="PooledValidationResult"/> (safe to dispose the pooled result immediately after).</summary>
   public static IResult Problem(in PooledValidationResult result, AspNetValidationOptions? options = null)
      => new ValidationProblemResult(result.ToFailure(), options);

   /// <summary>Creates a Minimal API <see cref="IResult"/> from an immutable <see cref="ValidationFailure"/>.</summary>
   public static IResult Problem(ValidationFailure failure, AspNetValidationOptions? options = null)
      => new ValidationProblemResult(failure, options);
}
