using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Engine;

/// <summary>
/// Internal helper merging per-call <see cref="ValidationOptions"/> over validator defaults and model-level failure modes.
/// </summary>
internal static class ValidationOptionsMerger
{
   /// <summary>Resolves the effective <see cref="ValidationOptions"/> for a validation invocation.</summary>
   public static ValidationOptions Merge<T>(in ValidationOptions defaultOptions, in ValidationOptions callOptions)
      where T : IStaticValidatable<T>
   {
      if (callOptions == default)
      {
         return !defaultOptions.HasExplicitFailureMode
            && T.DefaultFailureMode != ValidationFailureMode.CollectAll
            ? defaultOptions with { FailureMode = T.DefaultFailureMode }
            : defaultOptions;
      }

      var failureMode = callOptions.HasExplicitFailureMode
         ? callOptions.FailureMode
         : (defaultOptions.HasExplicitFailureMode ? defaultOptions.FailureMode : T.DefaultFailureMode);

      return new ValidationOptions
      {
         FailureMode = failureMode,
         MaxErrors = callOptions.MaxErrors > 0 ? callOptions.MaxErrors : defaultOptions.MaxErrors,
         MaxDepth = callOptions.MaxDepth > 0 ? callOptions.MaxDepth : defaultOptions.MaxDepth,
         RuleSet = callOptions.RuleSet ?? defaultOptions.RuleSet,
         Language = string.IsNullOrWhiteSpace(callOptions.Language) ? defaultOptions.Language : callOptions.Language,
         TimeProvider = callOptions.TimeProvider ?? defaultOptions.TimeProvider,
         IncludeAttemptedValues = callOptions.IncludeAttemptedValues || defaultOptions.IncludeAttemptedValues,
         TreatWarningsAsErrors = callOptions.TreatWarningsAsErrors || defaultOptions.TreatWarningsAsErrors
      };
   }
}
