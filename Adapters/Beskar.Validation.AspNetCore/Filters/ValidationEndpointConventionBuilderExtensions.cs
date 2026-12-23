using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Beskar.Validation.AspNetCore.Filters;

/// <summary>
/// C# 14 endpoint builder extensions attaching zero-reflection <see cref="BeskarValidationEndpointFilter{TRequest}"/> to Minimal API endpoints and route groups.
/// </summary>
public static class ValidationEndpointConventionBuilderExtensions
{
   extension<TBuilder>(TBuilder builder)
      where TBuilder : IEndpointConventionBuilder
   {
      /// <summary>Adds compile-time validation for <typeparamref name="TRequest"/> returning RFC 7807 / RFC 9457 Problem Details on failure.</summary>
      public TBuilder WithBeskarValidation<TRequest>(AspNetValidationOptions? options = null)
         where TRequest : IStaticValidatable<TRequest>
      {
         ArgumentNullException.ThrowIfNull(builder);

         return builder.AddEndpointFilter(new BeskarValidationEndpointFilter<TRequest>(options));
      }
   }
}
