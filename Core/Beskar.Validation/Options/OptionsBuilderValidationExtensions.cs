using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Beskar.Validation.Options;

/// <summary>
/// C# 14 extension methods attaching zero-reflection <c>Beskar.Validation</c> checks to <see cref="OptionsBuilder{TOptions}"/>.
/// </summary>
public static class OptionsBuilderValidationExtensions
{
   extension<TOptions>(OptionsBuilder<TOptions> builder)
      where TOptions : class, IStaticValidatable<TOptions>
   {
      /// <summary>Registers <see cref="BeskarValidateOptions{TOptions}"/> to validate <typeparamref name="TOptions"/> without reflection.</summary>
      public OptionsBuilder<TOptions> ValidateBeskar(ValidationOptions? options = null)
      {
         ArgumentNullException.ThrowIfNull(builder);

         builder.Services.AddSingleton<IValidateOptions<TOptions>>(sp =>
         {
            var baseOptions = options ?? sp.GetService<ValidationDefaultsHolder>()?.Options ?? ValidationOptions.Default;
            var clock = baseOptions.TimeProvider ?? sp.GetService<TimeProvider>();

            return new BeskarValidateOptions<TOptions>(
               builder.Name,
               sp.GetService<IValidationLocalizer>(),
               clock,
               baseOptions);
         });

         return builder;
      }
   }
}
