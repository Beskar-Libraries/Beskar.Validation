using System.Diagnostics.CodeAnalysis;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Pipelines.Models;
using Beskar.Validation.Pipelines.Options;
using Beskar.Validation.Pipelines.Stages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Validation.Pipelines.DependencyInjection;

/// <summary>
/// C# 14 extensions wiring <c>Beskar.Validation</c> into <c>Beskar.Pipelines</c> builders and inspecting failures from <see cref="PipelineContext"/>.
/// </summary>
public static class ValidationPipelineBuilderExtensions
{
   extension(IPipelineBuilder builder)
   {
      /// <summary>Registers <see cref="PipelineValidationOptions"/> and pre-handler validation stages on <paramref name="builder"/>.</summary>
      public IPipelineBuilder UseBeskarValidation(Action<PipelineValidationOptions>? configure = null)
      {
         ArgumentNullException.ThrowIfNull(builder);

         var options = new PipelineValidationOptions();
         configure?.Invoke(options);

         builder.Services.Replace(ServiceDescriptor.Singleton(options));
         builder.Services.TryAddSingleton(typeof(BeskarValidationStage<,>));
         builder.Services.TryAddSingleton(typeof(BeskarAsyncValidationStage<,>));

         return builder;
      }
   }

   extension(PipelineContext context)
   {
      /// <summary>Retrieves any structured <see cref="ValidationFailure"/> recorded by <see cref="BeskarValidationStage{TRequest, TResponse}"/> or <see cref="BeskarAsyncValidationStage{TRequest, TResponse}"/>.</summary>
      public bool TryGetValidationFailure([NotNullWhen(true)] out ValidationFailure? failure)
      {
         ArgumentNullException.ThrowIfNull(context);
         return context.TryGetItem(PipelineValidationContextKeys.ValidationFailure, out failure);
      }
   }
}
