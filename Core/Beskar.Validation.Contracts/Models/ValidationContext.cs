using System.Globalization;
using Beskar.Memory.Writers;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Stack-allocated validation state carrying zero-allocation path segments, lazy pooled error storage, deterministic time, and localization.
/// </summary>
public ref struct ValidationContext
{
   private readonly ValidationOptions _options;
   private readonly IValidationLocalizer? _localizer;
   private readonly TimeProvider _timeProvider;
   private readonly int _maxErrors;
   private readonly int _maxDepth;
   private readonly bool _discardErrors;
   private readonly bool _treatWarningsAsErrors;

   private ValidationErrorBuffer? _buffer;
   private int _bufferVersion;
   private ValidationPathStack _inlinePath;
   private List<ValidationPathSegment>? _overflowPath;
   private int _pathLength;
   private int _depth;
   private int _errorCount;
   private int _blockingErrorCount;
   private int _memberErrorCount;
   private bool _hasBlockingErrors;
   private bool _isTruncated;

   /// <summary>Initializes a new <see cref="ValidationContext"/>.</summary>
   public ValidationContext(
      in ValidationOptions options = default,
      IValidationLocalizer? localizer = null,
      bool discardErrors = false)
   {
      _options = options;
      _localizer = localizer;
      _timeProvider = options.EffectiveTimeProvider;
      _maxErrors = options.EffectiveMaxErrors;
      _maxDepth = options.EffectiveMaxDepth;
      _discardErrors = discardErrors;
      _treatWarningsAsErrors = options.TreatWarningsAsErrors;
      _buffer = null;
      _bufferVersion = 0;
      _inlinePath = default;
      _overflowPath = null;
      _pathLength = 0;
      _depth = 0;
      _errorCount = 0;
      _blockingErrorCount = 0;
      _memberErrorCount = 0;
      _hasBlockingErrors = false;
      _isTruncated = false;
   }

   /// <summary>Active validation options.</summary>
   public readonly ValidationOptions Options => _options;

   /// <summary>Injected deterministic clock for temporal validation rules.</summary>
   public readonly TimeProvider TimeProvider => _timeProvider;

   /// <summary>Resolved BCP-47 language tag.</summary>
   public readonly string Language => _options.EffectiveLanguage;

   /// <summary>Optional active rule set name.</summary>
   public readonly string? RuleSet => _options.RuleSet;

   /// <summary>Whether non-sensitive attempted values should be captured.</summary>
   public readonly bool IncludeAttemptedValues => _options.IncludeAttemptedValues;

   /// <summary>Whether at least one blocking error has been recorded.</summary>
   public readonly bool HasErrors => _hasBlockingErrors;

   /// <summary>Current number of recorded findings.</summary>
   public readonly int ErrorCount => _errorCount;

   /// <summary>Current nesting depth.</summary>
   public readonly int Depth => _depth;

   /// <summary>Whether validation should stop immediately (fail-fast triggered or error budget exhausted).</summary>
   public readonly bool ShouldStop =>
      (_discardErrors && _hasBlockingErrors)
      || (_options.FailureMode == ValidationFailureMode.FailFast && _hasBlockingErrors)
      || _isTruncated;

   /// <summary>Whether validation for the current member should stop.</summary>
   public readonly bool ShouldStopMember =>
      ShouldStop
      || (_options.FailureMode == ValidationFailureMode.FailFastPerMember && _memberErrorCount > 0);

   /// <summary>Returns <see langword="true"/> when a rule targeting <paramref name="ruleSet"/> should execute under the active options (supports <c>"*"</c> and comma-separated rule sets).</summary>
   public readonly bool MatchesRuleSet(string? ruleSet)
      => ValidationRuleSetMatcher.Matches(_options.RuleSet, ruleSet);

   /// <summary>Resets per-member failure tracking before validating a new property.</summary>
   public void BeginMember()
      => _memberErrorCount = 0;

   /// <summary>Saves the active outer member failure scope before entering a nested validation pass.</summary>
   public readonly ValidationMemberScope EnterNestedScope()
      => new(_memberErrorCount, _blockingErrorCount);

   /// <summary>Restores the outer member failure scope while propagating any blocking errors recorded inside the nested pass.</summary>
   public void ExitNestedScope(ValidationMemberScope scope)
      => _memberErrorCount = scope.MemberErrorCount + (_blockingErrorCount - scope.BlockingErrorCount);

   /// <summary>Attempts to enter a nested object or collection scope, emitting <c>validation.max_depth</c> when the limit is exceeded.</summary>
   public bool TryEnterDepth(string propertyName)
   {
      if (_depth >= _maxDepth)
      {
         AddError(
            propertyName,
            ValidationErrorCodes.MaxDepth,
            $"Maximum validation depth of {_maxDepth.ToString(CultureInfo.InvariantCulture)} was exceeded.");

         return false;
      }

      _depth++;
      return true;
   }

   /// <summary>Exits a previously entered nested depth scope.</summary>
   public void ExitDepth()
   {
      if (_depth > 0)
      {
         _depth--;
      }
   }

   /// <summary>Pushes a property segment onto the zero-allocation path stack.</summary>
   public void PushProperty(string name)
      => PushSegment(ValidationPathSegment.ForProperty(name));

   /// <summary>Pushes a collection index segment onto the zero-allocation path stack.</summary>
   public void PushIndex(int index)
      => PushSegment(ValidationPathSegment.ForIndex(index));

   /// <summary>Pushes a dictionary key segment onto the zero-allocation path stack.</summary>
   public void PushKey(string key)
      => PushSegment(ValidationPathSegment.ForDictionaryKey(key));

   /// <summary>Pops the most recently pushed path segment.</summary>
   public void PopSegment()
   {
      if (_pathLength <= 0)
      {
         return;
      }

      _pathLength--;

      if (_pathLength >= ValidationPathStack.Capacity && _overflowPath is not null)
      {
         _overflowPath.RemoveAt(_overflowPath.Count - 1);
      }
   }

   /// <summary>Records a validation finding at <paramref name="propertyName"/> relative to the current path stack.</summary>
   public void AddError(
      string propertyName,
      string code,
      string defaultMessage,
      ValidationSeverity severity = ValidationSeverity.Error,
      string? attemptedValue = null,
      string? ruleSet = null,
      string? min = null,
      string? max = null,
      string? target = null,
      string? extra = null,
      bool isSensitive = false)
   {
      var isBlocking = severity == ValidationSeverity.Error
         || (_treatWarningsAsErrors && severity == ValidationSeverity.Warning);

      if (_discardErrors)
      {
         if (isBlocking)
         {
            _hasBlockingErrors = true;
            _blockingErrorCount++;
            _memberErrorCount++;
         }

         return;
      }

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

      var fullPath = MaterializePath(propertyName);
      var finalMessage = _localizer is not null
         ? _localizer.Format(
            _options.Language ?? string.Empty,
            code,
            defaultMessage,
            new ValidationMessageArgs(fullPath, propertyName, min, max, target, extra)) ?? defaultMessage
         : defaultMessage;

      string? capturedValue = null;

      if (_options.IncludeAttemptedValues)
      {
         capturedValue = isSensitive ? "[REDACTED]" : attemptedValue;
      }

      EnsureBuffer();
      var finding = new ValidationError(fullPath, code, finalMessage, severity, capturedValue, ruleSet);
      _buffer!.Add(in finding, _treatWarningsAsErrors);

      _errorCount++;

      if (isBlocking)
      {
         _hasBlockingErrors = true;
         _blockingErrorCount++;
         _memberErrorCount++;
      }
   }

   /// <summary>Records a pre-constructed <see cref="ValidationError"/> directly.</summary>
   public void AddError(in ValidationError error)
   {
      var isBlocking = error.Severity == ValidationSeverity.Error
         || (_treatWarningsAsErrors && error.Severity == ValidationSeverity.Warning);

      if (_discardErrors)
      {
         if (isBlocking)
         {
            _hasBlockingErrors = true;
            _blockingErrorCount++;
            _memberErrorCount++;
         }

         return;
      }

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

      EnsureBuffer();
      _buffer!.Add(in error, _treatWarningsAsErrors);

      _errorCount++;

      if (isBlocking)
      {
         _hasBlockingErrors = true;
         _blockingErrorCount++;
         _memberErrorCount++;
      }
   }

   /// <summary>Builds the final <see cref="PooledValidationResult"/> transferring ownership of any lazily rented buffer.</summary>
   public PooledValidationResult Complete()
   {
      var buffer = _buffer;
      var version = _bufferVersion;
      _buffer = null;
      _bufferVersion = 0;
      return new PooledValidationResult(buffer, version);
   }

   /// <summary>Returns any lazily rented buffer if validation is abandoned without calling <see cref="Complete"/>.</summary>
   public void Abort()
   {
      if (_buffer is not null)
      {
         _buffer.TryReturn(_bufferVersion);
         _buffer = null;
         _bufferVersion = 0;
      }
   }

   private void EnsureBuffer()
   {
      if (_buffer is null)
      {
         _buffer = ValidationErrorPool.Shared.Rent(out _bufferVersion);
      }
   }

   private void PushSegment(in ValidationPathSegment segment)
   {
      if (_pathLength < ValidationPathStack.Capacity)
      {
         _inlinePath[_pathLength] = segment;
      }
      else
      {
         _overflowPath ??= new List<ValidationPathSegment>(4);
         _overflowPath.Add(segment);
      }

      _pathLength++;
   }

   private readonly string MaterializePath(string leafProperty)
   {
      if (_pathLength == 0)
      {
         return leafProperty ?? string.Empty;
      }

      var writer = new BufferWriter<char>(stackalloc char[256]);

      try
      {
         for (var i = 0; i < _pathLength; i++)
         {
            var seg = i < ValidationPathStack.Capacity
               ? _inlinePath[i]
               : _overflowPath![i - ValidationPathStack.Capacity];

            AppendSegment(ref writer, in seg);
         }

         if (!string.IsNullOrEmpty(leafProperty))
         {
            if (writer.WrittenSpan.Length > 0)
            {
               writer.Write('.');
            }

            writer.Write(leafProperty.AsSpan());
         }

         return new string(writer.WrittenSpan);
      }
      finally
      {
         writer.Dispose();
      }
   }

   private static void AppendSegment(ref BufferWriter<char> writer, in ValidationPathSegment segment)
   {
      switch (segment.Kind)
      {
         case ValidationPathSegmentKind.Property:
            if (!string.IsNullOrEmpty(segment.Text))
            {
               if (writer.WrittenSpan.Length > 0)
               {
                  writer.Write('.');
               }

               writer.Write(segment.Text.AsSpan());
            }

            break;

         case ValidationPathSegmentKind.Index:
            Span<char> indexChars = stackalloc char[16];
            segment.Index.TryFormat(indexChars, out var written, provider: CultureInfo.InvariantCulture);
            writer.Write('[');
            writer.Write(indexChars[..written]);
            writer.Write(']');
            break;

         case ValidationPathSegmentKind.DictionaryKey:
            writer.Write('[');
            writer.Write((segment.Text ?? string.Empty).AsSpan());
            writer.Write(']');
            break;
      }
   }
}
