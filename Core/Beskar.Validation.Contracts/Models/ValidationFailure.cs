using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Immutable snapshot of validation failures suitable for storing in <c>Result&lt;T, ValidationFailure&gt;</c>, logs, or HTTP responses without disposal requirements.
/// </summary>
public sealed class ValidationFailure
{
   private readonly ValidationError[] _errors;
   private readonly ReadOnlyCollection<ValidationError> _readOnlyErrors;

   /// <summary>Initializes a new <see cref="ValidationFailure"/> from a copied span of findings.</summary>
   public ValidationFailure(ReadOnlySpan<ValidationError> errors, bool isTruncated = false, bool warningsPromotedToErrors = false)
   {
      _errors = errors.Length == 0 ? [] : errors.ToArray();
      _readOnlyErrors = _errors.Length == 0 ? ReadOnlyCollection<ValidationError>.Empty : Array.AsReadOnly(_errors);
      IsTruncated = isTruncated;
      WarningsPromotedToErrors = warningsPromotedToErrors;
   }

   /// <summary>Initializes a new <see cref="ValidationFailure"/> containing a single error.</summary>
   public ValidationFailure(in ValidationError error)
   {
      _errors = [error];
      _readOnlyErrors = Array.AsReadOnly(_errors);
      IsTruncated = false;
      WarningsPromotedToErrors = false;
   }

   /// <summary>All recorded findings as a read-only list.</summary>
   public IReadOnlyList<ValidationError> Errors => _readOnlyErrors;

   /// <summary>All recorded findings as a read-only span.</summary>
   public ReadOnlySpan<ValidationError> AsSpan()
      => _errors;

   /// <summary>Total number of recorded findings.</summary>
   public int Count => _errors.Length;

   /// <summary>Whether additional errors were omitted because <see cref="ValidationOptions.MaxErrors"/> was reached.</summary>
   public bool IsTruncated { get; }

   /// <summary>Whether warnings were treated as blocking errors when this failure was captured.</summary>
   public bool WarningsPromotedToErrors { get; }

   /// <summary>Gets the first blocking error (or the first recorded finding when only non-blocking findings exist), or <see langword="default"/> when empty.</summary>
   public ValidationError FirstError
   {
      get
      {
         if (_errors.Length == 0)
         {
            return default;
         }

         for (var i = 0; i < _errors.Length; i++)
         {
            if (_errors[i].Severity == ValidationSeverity.Error
               || (WarningsPromotedToErrors && _errors[i].Severity == ValidationSeverity.Warning))
            {
               return _errors[i];
            }
         }

         return _errors[0];
      }
   }

   /// <summary>Whether any blocking finding is present.</summary>
   public bool HasBlockingErrors
   {
      get
      {
         for (var i = 0; i < _errors.Length; i++)
         {
            if (_errors[i].Severity == ValidationSeverity.Error
               || (WarningsPromotedToErrors && _errors[i].Severity == ValidationSeverity.Warning))
            {
               return true;
            }
         }

         return false;
      }
   }

   /// <summary>Converts this failure into an RFC 7807 / RFC 9457 <see cref="ValidationProblemDetails"/> object.</summary>
   public ValidationProblemDetails ToProblemDetails(in ValidationProblemOptions options = default)
   {
      var effective = WarningsPromotedToErrors && !options.IncludeWarnings
         ? options with { IncludeWarnings = true }
         : options;

      return ValidationProblemDetails.FromErrors(_errors, IsTruncated, in effective);
   }

   /// <summary>Writes this failure directly as RFC 7807 / RFC 9457 JSON to <paramref name="writer"/>.</summary>
   public void WriteProblemDetailsJson(Utf8JsonWriter writer, in ValidationProblemOptions options = default)
   {
      var effective = WarningsPromotedToErrors && !options.IncludeWarnings
         ? options with { IncludeWarnings = true }
         : options;

      ValidationProblemDetails.WriteErrorsJson(writer, _errors, IsTruncated, in effective);
   }

   /// <summary>Formats a concise single-line summary of the recorded validation errors.</summary>
   public string FormatSummary()
   {
      if (_errors.Length == 0)
      {
         return "Validation failed.";
      }

      if (_errors.Length == 1 && !IsTruncated)
      {
         var single = _errors[0];
         return string.IsNullOrEmpty(single.PropertyPath)
            ? single.Message
            : $"{single.PropertyPath}: {single.Message}";
      }

      var sb = new StringBuilder(_errors.Length * 48);

      for (var i = 0; i < _errors.Length; i++)
      {
         if (i > 0)
         {
            sb.Append("; ");
         }

         ref readonly var err = ref _errors[i];

         if (!string.IsNullOrEmpty(err.PropertyPath))
         {
            sb.Append(err.PropertyPath);
            sb.Append(": ");
         }

         sb.Append(err.Message);
      }

      if (IsTruncated)
      {
         sb.Append(string.Format(CultureInfo.InvariantCulture, " (truncated at {0} errors)", _errors.Length));
      }

      return sb.ToString();
   }

   /// <inheritdoc />
   public override string ToString()
      => FormatSummary();
}
