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
      => defaultOptions.MergeWith(in callOptions).WithModelDefaults<T>();

   /// <summary>Merges <paramref name="overrideOptions"/> over <paramref name="baseOptions"/> while preserving explicit opt-outs.</summary>
   public static ValidationOptions Merge(in ValidationOptions baseOptions, in ValidationOptions overrideOptions)
      => baseOptions.MergeWith(in overrideOptions);
}
