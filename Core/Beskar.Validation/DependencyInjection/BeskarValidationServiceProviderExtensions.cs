using Beskar.Validation.Contracts.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.DependencyInjection;

/// <summary>
/// C# 14 <see cref="IServiceProvider"/> extensions for resolving configured <c>Beskar.Validation</c> defaults.
/// </summary>
public static class BeskarValidationServiceProviderExtensions
{
   extension(IServiceProvider services)
   {
      /// <summary>Resolves configured default <see cref="ValidationOptions"/> including any DI-registered <see cref="TimeProvider"/>.</summary>
      public ValidationOptions GetBeskarValidationDefaults()
      {
         ArgumentNullException.ThrowIfNull(services);

         var options = services.GetService<ValidationDefaultsHolder>()?.Options ?? ValidationOptions.Default;

         if (options.TimeProvider is null && services.GetService<TimeProvider>() is { } clock)
         {
            options = options with { TimeProvider = clock };
         }

         return options;
      }
   }
}
