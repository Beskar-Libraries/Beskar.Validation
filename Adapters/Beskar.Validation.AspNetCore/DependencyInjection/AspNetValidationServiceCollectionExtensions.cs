using Beskar.Validation.AspNetCore.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Validation.AspNetCore.DependencyInjection;

/// <summary>
/// C# 14 <see cref="IServiceCollection"/> extensions registering ASP.NET Core RFC 7807 / RFC 9457 validation options.
/// </summary>
public static class AspNetValidationServiceCollectionExtensions
{
   extension(IServiceCollection services)
   {
      /// <summary>Configures <see cref="AspNetValidationOptions"/> for HTTP validation helpers and Minimal API filters.</summary>
      public IServiceCollection AddBeskarAspNetValidation(Action<AspNetValidationOptions>? configure = null)
      {
         ArgumentNullException.ThrowIfNull(services);

         var options = new AspNetValidationOptions();
         configure?.Invoke(options);

         services.Replace(ServiceDescriptor.Singleton(options));
         return services;
      }
   }
}
