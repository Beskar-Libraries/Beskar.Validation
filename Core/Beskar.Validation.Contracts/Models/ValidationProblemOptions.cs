namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Configuration for building or streaming RFC 7807 / RFC 9457 validation problem details.
/// </summary>
public readonly record struct ValidationProblemOptions
{
   /// <summary>Default RFC 9110 bad request type URI.</summary>
   public const string DefaultType = "https://tools.ietf.org/html/rfc9110#section-15.5.1";

   /// <summary>Default problem title.</summary>
   public const string DefaultTitle = "One or more validation errors occurred.";

   /// <summary>Default HTTP status code (400 Bad Request).</summary>
   public const int DefaultStatus = 400;

   private readonly bool _includeViolations;
   private readonly bool _hasExplicitIncludeViolations;

   /// <summary>Shared default RFC 7807 problem options.</summary>
   public static ValidationProblemOptions Default => new()
   {
      Type = DefaultType,
      Title = DefaultTitle,
      Status = DefaultStatus,
      IncludeViolations = true
   };

   /// <summary>URI reference identifying the problem type.</summary>
   public string? Type { get; init; }

   /// <summary>Short, human-readable summary of the problem type.</summary>
   public string? Title { get; init; }

   /// <summary>HTTP status code (for example 400 or 422); defaults to 400 when 0 or negative.</summary>
   public int Status { get; init; }

   /// <summary>Optional human-readable explanation specific to this occurrence.</summary>
   public string? Detail { get; init; }

   /// <summary>Optional URI reference identifying the specific occurrence of the problem.</summary>
   public string? Instance { get; init; }

   /// <summary>Optional trace or correlation identifier.</summary>
   public string? TraceId { get; init; }

   /// <summary>When <see langword="true"/> (default), emits the structured RFC 9457 <c>violations</c> array alongside grouped <c>errors</c>.</summary>
   public bool IncludeViolations
   {
      get => !_hasExplicitIncludeViolations || _includeViolations;
      init
      {
         _includeViolations = value;
         _hasExplicitIncludeViolations = true;
      }
   }

   /// <summary>When <see langword="true"/>, includes warnings (but not informational findings) alongside errors.</summary>
   public bool IncludeWarnings { get; init; }

   /// <summary>When <see langword="true"/>, includes warnings and informational findings alongside errors.</summary>
   public bool IncludeNonErrors { get; init; }

   /// <summary>Gets the effective type URI.</summary>
   public string EffectiveType => string.IsNullOrWhiteSpace(Type) ? DefaultType : Type;

   /// <summary>Gets the effective problem title.</summary>
   public string EffectiveTitle => string.IsNullOrWhiteSpace(Title) ? DefaultTitle : Title;

   /// <summary>Gets the effective HTTP status code.</summary>
   public int EffectiveStatus => Status > 0 ? Status : DefaultStatus;
}
