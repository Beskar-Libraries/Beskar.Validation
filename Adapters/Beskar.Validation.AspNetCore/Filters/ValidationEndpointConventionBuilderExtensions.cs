using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Beskar.Validation.AspNetCore.Filters;

/// <summary>
/// C# 14 endpoint builder extensions attaching zero-reflection <see cref="BeskarValidationEndpointFilter{TRequest}"/> to Minimal API endpoints and route groups.
/// </summary>
public static class ValidationEndpointConventionBuilderExtensions
{
   extension(RouteHandlerBuilder builder)
   {
      /// <summary>Adds compile-time validation for <typeparamref name="TRequest"/> returning RFC 7807 / RFC 9457 Problem Details on failure.</summary>
      public RouteHandlerBuilder WithBeskarValidation<TRequest>(AspNetValidationOptions? options = null)
         where TRequest : IStaticValidatable<TRequest>
      {
         ArgumentNullException.ThrowIfNull(builder);

         return builder.AddEndpointFilterFactory((factoryContext, next) =>
            BeskarValidationEndpointFilter<TRequest>.CreateFilterDelegate(factoryContext.MethodInfo, options, next));
      }
   }

   extension(RouteGroupBuilder builder)
   {
      /// <summary>Adds compile-time validation for <typeparamref name="TRequest"/> to all endpoints in this route group.</summary>
      public RouteGroupBuilder WithBeskarValidation<TRequest>(AspNetValidationOptions? options = null)
         where TRequest : IStaticValidatable<TRequest>
      {
         ArgumentNullException.ThrowIfNull(builder);

         return builder.AddEndpointFilterFactory((factoryContext, next) =>
            BeskarValidationEndpointFilter<TRequest>.CreateFilterDelegate(factoryContext.MethodInfo, options, next));
      }
   }
}
