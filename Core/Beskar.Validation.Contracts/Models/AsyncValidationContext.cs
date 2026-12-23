using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Heap-safe validation context for asynchronous domain rules (such as database uniqueness checks) backed by the same pooled error buffer.
/// </summary>
public sealed class AsyncValidationContext
{
   private readonly ValidationOptions _options;
   private readonly IValidationLocalizer? _localizer;
   private readonly int _maxErrors;
   private readonly bool _treatWarningsAsErrors;

   private ValidationErrorBuffer? _buffer;
   private int _bufferVersion;
   private int _errorCount;
   private bool _hasBlockingErrors;
   private bool _isTruncated;

   /// <summary>Initializes a new <see cref="AsyncValidationContext"/>.</summary>
   public AsyncValidationContext(
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null,
      IServiceProvider? services = null)
   {
      _options = options;
      _localizer = localizer;
      Services = services;
      TimeProvider = options.EffectiveTimeProvider;
      _maxErrors = options.EffectiveMaxErrors;
      _treatWarningsAsErrors = options.TreatWarningsAsErrors;
   }

   /// <summary>Active validation options.</summary>
   public ValidationOptions Options => _options;

   /// <summary>Injected deterministic clock.</summary>
   public TimeProvider TimeProvider { get; }

   /// <summary>Optional scoped <see cref="IServiceProvider"/> available to async domain validators.</summary>
   public IServiceProvider? Services { get; }

   /// <summary>Resolved BCP-47 language tag.</summary>
   public string Language => _options.EffectiveLanguage;

   /// <summary>Whether at least one blocking error has been recorded.</summary>
   public bool HasErrors => _hasBlockingErrors;

   /// <summary>Current number of recorded findings.</summary>
   public int ErrorCount => _errorCount;

   /// <summary>Whether additional findings were dropped because <c>MaxErrors</c> was reached.</summary>
   public bool IsTruncated => _isTruncated;

   /// <summary>Whether async validation should stop immediately.</summary>
   public bool ShouldStop =>
      (_options.FailureMode == ValidationFailureMode.FailFast && _hasBlockingErrors)
      || _isTruncated;

   /// <summary>Returns <see langword="true"/> when a rule targeting <paramref name="ruleSet"/> should execute under the active options (supports <c>"*"</c> and comma-separated rule sets).</summary>
   public bool MatchesRuleSet(string? ruleSet)
      => ValidationRuleSetMatcher.Matches(_options.RuleSet, ruleSet);

   /// <summary>Records an asynchronous validation finding.</summary>
   public void AddError(
      string propertyPath,
      string code,
      string defaultMessage,
      ValidationSeverity severity = ValidationSeverity.Error,
      string? attemptedValue = null,
      string? ruleSet = null,
      bool isSensitive = false)
   {
      if (_isTruncated)
      {
         return;
      }

      if (_errorCount >= _maxErrors)
      {
         _isTruncated = true;
         _buffer?.MarkTruncated();
         return;
      }

      var path = propertyPath ?? string.Empty;
      var lastDot = path.LastIndexOf('.');
      var leafName = lastDot >= 0 && lastDot + 1 < path.Length ? path[(lastDot + 1)..] : path;
      var finalMessage = _localizer is not null
         ? _localizer.Format(
            _options.Language ?? string.Empty,
            code,
            defaultMessage,
            new ValidationMessageArgs(path, leafName)) ?? defaultMessage
         : defaultMessage;

      string? capturedValue = null;

      if (_options.IncludeAttemptedValues)
      {
         capturedValue = isSensitive ? "[REDACTED]" : attemptedValue;
      }

      _buffer ??= ValidationErrorPool.Shared.Rent(out _bufferVersion);

      var finding = new ValidationError(path, code, finalMessage, severity, capturedValue, ruleSet);
      _buffer.Add(in finding, _treatWarningsAsErrors);
      _errorCount++;

      if (severity == ValidationSeverity.Error || (_treatWarningsAsErrors && severity == ValidationSeverity.Warning))
      {
         _hasBlockingErrors = true;
      }
   }

   /// <summary>Imports findings from a synchronous <see cref="PooledValidationResult"/> without losing pool safety.</summary>
   public void Import(in PooledValidationResult syncResult)
   {
      var errors = syncResult.Errors;

      for (var i = 0; i < errors.Length; i++)
      {
         if (_errorCount >= _maxErrors)
         {
            _isTruncated = true;
            _buffer?.MarkTruncated();
            break;
         }

         _buffer ??= ValidationErrorPool.Shared.Rent(out _bufferVersion);
         ref readonly var err = ref errors[i];
         _buffer.Add(in err, _treatWarningsAsErrors);
         _errorCount++;

         if (err.Severity == ValidationSeverity.Error || (_treatWarningsAsErrors && err.Severity == ValidationSeverity.Warning))
         {
            _hasBlockingErrors = true;
         }
      }

      if (syncResult.IsTruncated)
      {
         _isTruncated = true;
         _buffer?.MarkTruncated();
      }
   }

   /// <summary>Completes validation and transfers ownership of any pooled error buffer into a <see cref="PooledValidationResult"/>.</summary>
   public PooledValidationResult Complete()
   {
      var buffer = _buffer;
      var version = _bufferVersion;
      _buffer = null;
      _bufferVersion = 0;
      return new PooledValidationResult(buffer, version);
   }

   /// <summary>Returns any rented error buffer when async validation is aborted by an exception or cancellation.</summary>
   public void Abort()
   {
      if (_buffer is not null)
      {
         _buffer.TryReturn(_bufferVersion);
         _buffer = null;
         _bufferVersion = 0;
      }
   }
}
