using Beskar.Validation.Contracts.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Validation.DependencyInjection;

/// <summary>
/// C# 14 <see cref="IServiceCollection"/> extensions for registering <c>Beskar.Validation</c>.
/// </summary>
public static class BeskarValidationServiceCollectionExtensions
{
   extension(IServiceCollection services)
   {
      /// <summary>Adds core <c>Beskar.Validation</c> services and returns a fluent <see cref="BeskarValidationBuilder"/>.</summary>
      public BeskarValidationBuilder AddBeskarValidation(ValidationOptions? defaultOptions = null)
      {
         ArgumentNullException.ThrowIfNull(services);

         if (defaultOptions.HasValue)
         {
            services.Replace(ServiceDescriptor.Singleton(new ValidationDefaultsHolder(defaultOptions.Value)));
         }
         else
         {
            services.TryAddSingleton(new ValidationDefaultsHolder(ValidationOptions.Default));
         }

         return new BeskarValidationBuilder(services);
      }
   }
}
