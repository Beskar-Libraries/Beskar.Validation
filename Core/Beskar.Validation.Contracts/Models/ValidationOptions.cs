using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Per-call configuration controlling failure mode, bounds, rule sets, localization, and clock injection.
/// </summary>
public readonly record struct ValidationOptions
{
   /// <summary>Default maximum number of errors collected per validation pass.</summary>
   public const int DefaultMaxErrors = 64;

   /// <summary>Default maximum nested object and collection recursion depth.</summary>
   public const int DefaultMaxDepth = 32;

   private readonly ValidationFailureMode _failureMode;
   private readonly bool _hasExplicitFailureMode;
   private readonly bool _includeAttemptedValues;
   private readonly bool _hasExplicitIncludeAttemptedValues;
   private readonly bool _treatWarningsAsErrors;
   private readonly bool _hasExplicitTreatWarningsAsErrors;

   /// <summary>Shared default validation options.</summary>
   public static ValidationOptions Default => new()
   {
      MaxErrors = DefaultMaxErrors,
      MaxDepth = DefaultMaxDepth
   };

   /// <summary>Controls whether validation collects all errors, fails fast globally, or fails fast per member.</summary>
   public ValidationFailureMode FailureMode
   {
      get => _failureMode;
      init
      {
         _failureMode = value;
         _hasExplicitFailureMode = true;
      }
   }

   /// <summary>Whether <see cref="FailureMode"/> was explicitly configured by the caller.</summary>
   public bool HasExplicitFailureMode => _hasExplicitFailureMode;

   /// <summary>Maximum number of recorded findings before truncation (defaults to 64 when 0 or negative).</summary>
   public int MaxErrors { get; init; }

   /// <summary>Maximum nested object and collection depth before emitting <c>validation.max_depth</c> (defaults to 32 when 0 or negative).</summary>
   public int MaxDepth { get; init; }

   /// <summary>Optional active rule set filter; when null or empty, only default rules run unless explicitly matched.</summary>
   public string? RuleSet { get; init; }

   /// <summary>BCP-47 language code passed to <c>IValidationLocalizer</c> (defaults to <c>"en"</c>).</summary>
   public string? Language { get; init; }

   /// <summary>Deterministic clock used by temporal validation rules (defaults to <see cref="System.TimeProvider.System"/>).</summary>
   public TimeProvider? TimeProvider { get; init; }

   /// <summary>When <see langword="true"/>, records non-sensitive attempted values on errors; defaults to <see langword="false"/> to prevent PII leakage.</summary>
   public bool IncludeAttemptedValues
   {
      get => _includeAttemptedValues;
      init
      {
         _includeAttemptedValues = value;
         _hasExplicitIncludeAttemptedValues = true;
      }
   }

   /// <summary>Whether <see cref="IncludeAttemptedValues"/> was explicitly configured by the caller.</summary>
   public bool HasExplicitIncludeAttemptedValues => _hasExplicitIncludeAttemptedValues;

   /// <summary>When <see langword="true"/>, treats <see cref="ValidationSeverity.Warning"/> findings as blocking errors.</summary>
   public bool TreatWarningsAsErrors
   {
      get => _treatWarningsAsErrors;
      init
      {
         _treatWarningsAsErrors = value;
         _hasExplicitTreatWarningsAsErrors = true;
      }
   }

   /// <summary>Whether <see cref="TreatWarningsAsErrors"/> was explicitly configured by the caller.</summary>
   public bool HasExplicitTreatWarningsAsErrors => _hasExplicitTreatWarningsAsErrors;

   /// <summary>Gets the effective bounded maximum error count.</summary>
   public int EffectiveMaxErrors => MaxErrors > 0 ? MaxErrors : DefaultMaxErrors;

   /// <summary>Gets the effective bounded maximum nesting depth.</summary>
   public int EffectiveMaxDepth => MaxDepth > 0 ? MaxDepth : DefaultMaxDepth;

   /// <summary>Gets the effective language code.</summary>
   public string EffectiveLanguage => string.IsNullOrWhiteSpace(Language) ? "en" : Language;

   /// <summary>Gets the effective <see cref="System.TimeProvider"/>.</summary>
   public TimeProvider EffectiveTimeProvider => TimeProvider ?? TimeProvider.System;

   /// <summary>Merges <paramref name="overrides"/> over this instance while preserving explicit opt-outs.</summary>
   public ValidationOptions MergeWith(in ValidationOptions overrides)
   {
      if (overrides == default)
      {
         return this;
      }

      var merged = new ValidationOptions
      {
         MaxErrors = overrides.MaxErrors > 0 ? overrides.MaxErrors : MaxErrors,
         MaxDepth = overrides.MaxDepth > 0 ? overrides.MaxDepth : MaxDepth,
         RuleSet = overrides.RuleSet ?? RuleSet,
         Language = string.IsNullOrWhiteSpace(overrides.Language) ? Language : overrides.Language,
         TimeProvider = overrides.TimeProvider ?? TimeProvider
      };

      if (overrides.HasExplicitFailureMode)
      {
         merged = merged with { FailureMode = overrides.FailureMode };
      }
      else if (HasExplicitFailureMode)
      {
         merged = merged with { FailureMode = FailureMode };
      }

      if (overrides.HasExplicitIncludeAttemptedValues)
      {
         merged = merged with { IncludeAttemptedValues = overrides.IncludeAttemptedValues };
      }
      else if (HasExplicitIncludeAttemptedValues)
      {
         merged = merged with { IncludeAttemptedValues = IncludeAttemptedValues };
      }

      if (overrides.HasExplicitTreatWarningsAsErrors)
      {
         merged = merged with { TreatWarningsAsErrors = overrides.TreatWarningsAsErrors };
      }
      else if (HasExplicitTreatWarningsAsErrors)
      {
         merged = merged with { TreatWarningsAsErrors = TreatWarningsAsErrors };
      }

      return merged;
   }

   /// <summary>Applies <typeparamref name="T"/>'s default failure mode when no explicit failure mode was configured.</summary>
   public ValidationOptions WithModelDefaults<T>()
      where T : IStaticValidatable<T>
      => !HasExplicitFailureMode && T.DefaultFailureMode != ValidationFailureMode.CollectAll
         ? this with { FailureMode = T.DefaultFailureMode }
         : this;
}
