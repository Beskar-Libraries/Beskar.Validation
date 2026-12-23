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
      var merged = Merge(in defaultOptions, in callOptions);

      return !merged.HasExplicitFailureMode && T.DefaultFailureMode != ValidationFailureMode.CollectAll
         ? merged with { FailureMode = T.DefaultFailureMode }
         : merged;
   }

   /// <summary>Merges <paramref name="overrideOptions"/> over <paramref name="baseOptions"/> while preserving explicit opt-outs.</summary>
   public static ValidationOptions Merge(in ValidationOptions baseOptions, in ValidationOptions overrideOptions)
   {
      if (overrideOptions == default)
      {
         return baseOptions;
      }

      var merged = new ValidationOptions
      {
         MaxErrors = overrideOptions.MaxErrors > 0 ? overrideOptions.MaxErrors : baseOptions.MaxErrors,
         MaxDepth = overrideOptions.MaxDepth > 0 ? overrideOptions.MaxDepth : baseOptions.MaxDepth,
         RuleSet = overrideOptions.RuleSet ?? baseOptions.RuleSet,
         Language = string.IsNullOrWhiteSpace(overrideOptions.Language) ? baseOptions.Language : overrideOptions.Language,
         TimeProvider = overrideOptions.TimeProvider ?? baseOptions.TimeProvider
      };

      if (overrideOptions.HasExplicitFailureMode)
      {
         merged = merged with { FailureMode = overrideOptions.FailureMode };
      }
      else if (baseOptions.HasExplicitFailureMode)
      {
         merged = merged with { FailureMode = baseOptions.FailureMode };
      }

      if (overrideOptions.HasExplicitIncludeAttemptedValues)
      {
         merged = merged with { IncludeAttemptedValues = overrideOptions.IncludeAttemptedValues };
      }
      else if (baseOptions.HasExplicitIncludeAttemptedValues)
      {
         merged = merged with { IncludeAttemptedValues = baseOptions.IncludeAttemptedValues };
      }

      if (overrideOptions.HasExplicitTreatWarningsAsErrors)
      {
         merged = merged with { TreatWarningsAsErrors = overrideOptions.TreatWarningsAsErrors };
      }
      else if (baseOptions.HasExplicitTreatWarningsAsErrors)
      {
         merged = merged with { TreatWarningsAsErrors = baseOptions.TreatWarningsAsErrors };
      }

      return merged;
   }
}
