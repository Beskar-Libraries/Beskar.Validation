using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Pipelines.Options;

/// <summary>
/// Configuration for <c>Beskar.Validation.Pipelines</c> pre-handler validation stages.
/// </summary>
public sealed class PipelineValidationOptions
{
   /// <summary>Optional global failure mode override; when <see langword="null"/> (default), each model's <c>[Validate(DefaultFailureMode = ...)]</c> is honored.</summary>
   public ValidationFailureMode? FailureMode { get; set; }

   /// <summary>Maximum number of validation errors captured per request (defaults to 64).</summary>
   public int MaxErrors { get; set; } = 64;

   /// <summary>Maximum nested object and collection depth (defaults to 32).</summary>
   public int MaxDepth { get; set; } = 32;

   /// <summary>When <see langword="true"/>, captures non-sensitive attempted values on recorded errors.</summary>
   public bool IncludeAttemptedValues { get; set; }

   /// <summary>When <see langword="true"/>, treats validation warnings as blocking errors.</summary>
   public bool TreatWarningsAsErrors { get; set; }

   /// <summary>When <see langword="true"/> (default), attaches the immutable <c>ValidationFailure</c> to <c>PipelineContext</c> for downstream RFC 7807 / RFC 9457 rendering.</summary>
   public bool StoreFailureInContext { get; set; } = true;

   /// <summary>Optional active rule set applied to all validated pipeline requests.</summary>
   public string? RuleSet { get; set; }

   /// <summary>When <see langword="true"/>, includes all recorded findings in the <c>PipelineError.Message</c> summary rather than only the first error.</summary>
   public bool FormatAllErrorsInMessage { get; set; } = true;
}
