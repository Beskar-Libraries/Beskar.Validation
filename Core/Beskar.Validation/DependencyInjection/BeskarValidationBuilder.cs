using System.Diagnostics.CodeAnalysis;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Validation.DependencyInjection;

/// <summary>
/// Fluent builder for configuring <c>Beskar.Validation</c> services, localizers, observers, and closed-generic validators.
/// </summary>
public sealed class BeskarValidationBuilder
{
   /// <summary>Initializes a new <see cref="BeskarValidationBuilder"/>.</summary>
   public BeskarValidationBuilder(IServiceCollection services)
   {
      ArgumentNullException.ThrowIfNull(services);
      Services = services;
   }

   /// <summary>Underlying <see cref="IServiceCollection"/>.</summary>
   public IServiceCollection Services { get; }

   /// <summary>Registers a singleton <see cref="IValidationLocalizer"/> instance.</summary>
   public BeskarValidationBuilder UseLocalizer(IValidationLocalizer localizer)
   {
      ArgumentNullException.ThrowIfNull(localizer);

      Services.Replace(ServiceDescriptor.Singleton(localizer));
      return this;
   }

   /// <summary>Registers <typeparamref name="TLocalizer"/> as the singleton <see cref="IValidationLocalizer"/>.</summary>
   public BeskarValidationBuilder UseLocalizer<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TLocalizer>()
      where TLocalizer : class, IValidationLocalizer
   {
      Services.Replace(ServiceDescriptor.Singleton<IValidationLocalizer, TLocalizer>());
      return this;
   }

   /// <summary>Registers a singleton <see cref="IValidationObserver"/> instance.</summary>
   public BeskarValidationBuilder UseObserver(IValidationObserver observer)
   {
      ArgumentNullException.ThrowIfNull(observer);

      Services.Replace(ServiceDescriptor.Singleton(observer));
      return this;
   }

   /// <summary>Registers <typeparamref name="TObserver"/> as the singleton <see cref="IValidationObserver"/>.</summary>
   public BeskarValidationBuilder UseObserver<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TObserver>()
      where TObserver : class, IValidationObserver
   {
      Services.Replace(ServiceDescriptor.Singleton<IValidationObserver, TObserver>());
      return this;
   }

   /// <summary>Registers default <see cref="ValidationOptions"/> applied to DI-resolved validators.</summary>
   public BeskarValidationBuilder ConfigureDefaults(ValidationOptions options)
   {
      Services.Replace(ServiceDescriptor.Singleton(new ValidationDefaultsHolder(options)));
      return this;
   }

   /// <summary>Registers closed-generic NativeAOT-safe <see cref="IValidator{T}"/> and <see cref="IAsyncValidator{T}"/> for <typeparamref name="T"/>.</summary>
   public BeskarValidationBuilder AddValidator<T>()
      where T : IStaticValidatable<T>
   {
      Services.TryAddSingleton<IValidator<T>>(static sp =>
      {
         var baseOptions = ResolveBaseOptions(sp);

         return new StaticValidator<T>(
            sp.GetService<IValidationLocalizer>(),
            sp.GetService<IValidationObserver>(),
            baseOptions);
      });

      Services.TryAddScoped<IAsyncValidator<T>>(static sp =>
      {
         var baseOptions = ResolveBaseOptions(sp);

         return new CompositeAsyncValidator<T>(
            sp.GetRequiredService<IValidator<T>>(),
            sp.GetService<IValidationLocalizer>(),
            sp.GetService<IValidationObserver>(),
            sp,
            baseOptions);
      });

      return this;
   }

   private static ValidationOptions ResolveBaseOptions(IServiceProvider sp)
   {
      var baseOptions = sp.GetService<ValidationDefaultsHolder>()?.Options ?? ValidationOptions.Default;

      if (baseOptions.TimeProvider is null && sp.GetService<TimeProvider>() is { } diClock)
      {
         baseOptions = baseOptions with { TimeProvider = diClock };
      }

      return baseOptions;
   }
}
