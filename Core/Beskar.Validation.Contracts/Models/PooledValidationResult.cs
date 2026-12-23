using System.Buffers;
using System.Text.Json;
using Beskar.Memory.Results;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Zero-allocation happy-path validation result backed by a lazily rented pooled error buffer on failure.
/// </summary>
public readonly struct PooledValidationResult : IDisposable
{
   private readonly ValidationErrorBuffer? _buffer;
   private readonly int _version;

   internal PooledValidationResult(ValidationErrorBuffer? buffer, int version)
   {
      _buffer = buffer;
      _version = version;
   }

   /// <summary>Gets a valid zero-allocation result with no findings.</summary>
   public static PooledValidationResult Valid => default;

   /// <summary>Whether validation succeeded with zero blocking errors.</summary>
   public bool IsValid
   {
      get
      {
         if (_buffer is null)
         {
            return true;
         }

         _buffer.ThrowIfStale(_version);
         return !_buffer.HasBlockingErrors;
      }
   }

   /// <summary>Whether validation failed with one or more blocking errors.</summary>
   public bool IsInvalid => !IsValid;

   /// <summary>Whether at least one warning finding was recorded.</summary>
   public bool HasWarnings
   {
      get
      {
         if (_buffer is null)
         {
            return false;
         }

         _buffer.ThrowIfStale(_version);
         return _buffer.HasWarnings;
      }
   }

   /// <summary>Whether additional errors were dropped due to <see cref="ValidationOptions.MaxErrors"/>.</summary>
   public bool IsTruncated
   {
      get
      {
         if (_buffer is null)
         {
            return false;
         }

         _buffer.ThrowIfStale(_version);
         return _buffer.IsTruncated;
      }
   }

   /// <summary>Total number of recorded findings (errors, warnings, and info entries).</summary>
   public int Count
   {
      get
      {
         if (_buffer is null)
         {
            return 0;
         }

         _buffer.ThrowIfStale(_version);
         return _buffer.Count;
      }
   }

   /// <summary>Read-only span of all recorded findings.</summary>
   public ReadOnlySpan<ValidationError> Errors => _buffer is null
      ? ReadOnlySpan<ValidationError>.Empty
      : _buffer.GetSpan(_version);

   /// <summary>Gets the first blocking finding (or the first recorded finding when only non-blocking findings exist), or <see langword="default"/> when empty.</summary>
   public ValidationError FirstError
   {
      get
      {
         var errors = Errors;

         if (errors.Length == 0)
         {
            return default;
         }

         var promoted = _buffer!.WarningsPromotedToErrors;

         for (var i = 0; i < errors.Length; i++)
         {
            if (errors[i].Severity == Contracts.Enums.ValidationSeverity.Error
               || (promoted && errors[i].Severity == Contracts.Enums.ValidationSeverity.Warning))
            {
               return errors[i];
            }
         }

         return errors[0];
      }
   }

   /// <summary>Whether warnings were promoted to blocking errors during validation.</summary>
   public bool WarningsPromotedToErrors
   {
      get
      {
         if (_buffer is null)
         {
            return false;
         }

         _buffer.ThrowIfStale(_version);
         return _buffer.WarningsPromotedToErrors;
      }
   }

   /// <summary>Freezes the pooled findings into an immutable <see cref="ValidationFailure"/> that does not require disposal.</summary>
   public ValidationFailure ToFailure()
   {
      if (_buffer is null)
      {
         return new ValidationFailure(ReadOnlySpan<ValidationError>.Empty, false);
      }

      var errors = _buffer.GetSpan(_version);
      return new ValidationFailure(errors, _buffer.IsTruncated, _buffer.WarningsPromotedToErrors);
   }

   /// <summary>Builds an RFC 7807 / RFC 9457 <see cref="ValidationProblemDetails"/> from the recorded findings.</summary>
   public ValidationProblemDetails ToProblemDetails(in ValidationProblemOptions options = default)
   {
      if (_buffer is null)
      {
         return ValidationProblemDetails.FromErrors(ReadOnlySpan<ValidationError>.Empty, false, in options);
      }

      var errors = _buffer.GetSpan(_version);
      var effective = _buffer.WarningsPromotedToErrors && !options.IncludeWarnings
         ? options with { IncludeWarnings = true }
         : options;

      return ValidationProblemDetails.FromErrors(errors, _buffer.IsTruncated, in effective);
   }

   /// <summary>Streams RFC 7807 / RFC 9457 JSON directly to <paramref name="writer"/> without allocating intermediate dictionaries.</summary>
   public void WriteProblemDetailsJson(Utf8JsonWriter writer, in ValidationProblemOptions options = default)
   {
      if (_buffer is null)
      {
         ValidationProblemDetails.WriteErrorsJson(writer, ReadOnlySpan<ValidationError>.Empty, false, in options);
         return;
      }

      var errors = _buffer.GetSpan(_version);
      var effective = _buffer.WarningsPromotedToErrors && !options.IncludeWarnings
         ? options with { IncludeWarnings = true }
         : options;

      ValidationProblemDetails.WriteErrorsJson(writer, errors, _buffer.IsTruncated, in effective);
   }

   /// <summary>Streams RFC 7807 / RFC 9457 JSON directly into an <see cref="IBufferWriter{T}"/> using a pooled <see cref="Utf8JsonWriter"/> for zero steady-state allocations.</summary>
   public void WriteProblemDetailsJson(IBufferWriter<byte> bufferWriter, in ValidationProblemOptions options = default)
   {
      ArgumentNullException.ThrowIfNull(bufferWriter);

      var pooledWriter = ValidationJsonWriterPool.Rent(bufferWriter);

      try
      {
         WriteProblemDetailsJson(pooledWriter, in options);
         pooledWriter.Flush();
      }
      finally
      {
         ValidationJsonWriterPool.Return(pooledWriter);
      }
   }

   /// <summary>Streams RFC 7807 / RFC 9457 JSON directly into an <see cref="IBufferWriter{T}"/> with custom <see cref="JsonWriterOptions"/>.</summary>
   public void WriteProblemDetailsJson(IBufferWriter<byte> bufferWriter, in ValidationProblemOptions options, JsonWriterOptions jsonOptions)
   {
      ArgumentNullException.ThrowIfNull(bufferWriter);

      using var writer = new Utf8JsonWriter(bufferWriter, jsonOptions);
      WriteProblemDetailsJson(writer, in options);
      writer.Flush();
   }

   /// <summary>Converts this validation outcome into a <see cref="Result{TSuccess, TError}"/> from <c>Beskar.Memory</c>.</summary>
   public Result<T, ValidationFailure> ToResult<T>(T value)
      => IsValid
         ? new Result<T, ValidationFailure>(value)
         : new Result<T, ValidationFailure>(ToFailure());

   /// <summary>Converts this validation outcome into a <see cref="VoidResult{TError}"/> from <c>Beskar.Memory</c>.</summary>
   public VoidResult<ValidationFailure> ToVoidResult()
      => IsValid
         ? new VoidResult<ValidationFailure>()
         : new VoidResult<ValidationFailure>(ToFailure());

   /// <summary>Returns any rented error buffer back to the shared pool safely (idempotent across double disposal).</summary>
   public void Dispose()
   {
      _buffer?.TryReturn(_version);
   }
}
