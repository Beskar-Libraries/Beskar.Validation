using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Pipelines.Tests;

[Validate(DefaultFailureMode = ValidationFailureMode.FailFast)]
public sealed partial class ThrowingAsyncPipelineCommand
   : ICommand<PipelineResult<string>>, IAsyncCustomValidatable
{
   public bool ShouldThrow { get; init; }

   public int AsyncChecksRun { get; private set; }

   public ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct = default)
   {
      AsyncChecksRun++;
      context.AddError("First", "async.first", "First async error.");

      if (ShouldThrow)
      {
         throw new InvalidOperationException("Pipeline async validator boom");
      }

      if (!context.ShouldStop)
      {
         AsyncChecksRun++;
         context.AddError("Second", "async.second", "Second async error.");
      }

      return ValueTask.CompletedTask;
   }
}
