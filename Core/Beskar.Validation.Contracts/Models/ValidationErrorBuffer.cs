using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Pooled, version-stamped mutable error buffer preventing heap allocations across repeated validation failures and guarding against double disposal.
/// </summary>
public sealed class ValidationErrorBuffer
{
   private const int DefaultCapacity = 8;
   private const int MaxRetainedCapacity = 128;

   private readonly ValidationErrorPool? _ownerPool;
   private ValidationError[] _items = new ValidationError[DefaultCapacity];
   private int _count;
   private int _version = 1;
   private bool _hasBlockingErrors;
   private bool _hasWarnings;
   private bool _warningsPromotedToErrors;
   private bool _isTruncated;

   /// <summary>Initializes a new <see cref="ValidationErrorBuffer"/> associated with an optional owning pool.</summary>
   internal ValidationErrorBuffer(ValidationErrorPool? ownerPool = null)
      => _ownerPool = ownerPool;

   /// <summary>Owning pool that created this buffer, if any.</summary>
   internal ValidationErrorPool? OwnerPool => _ownerPool;

   /// <summary>Current monotonic lease generation token.</summary>
   public int Version => Volatile.Read(ref _version);

   /// <summary>Number of findings stored in this buffer.</summary>
   public int Count => _count;

   /// <summary>Whether at least one blocking error has been recorded.</summary>
   public bool HasBlockingErrors => _hasBlockingErrors;

   /// <summary>Whether at least one warning has been recorded.</summary>
   public bool HasWarnings => _hasWarnings;

   /// <summary>Whether warnings were promoted to blocking errors during this validation pass.</summary>
   public bool WarningsPromotedToErrors => _warningsPromotedToErrors;

   /// <summary>Whether additional findings were dropped because <c>MaxErrors</c> was reached.</summary>
   public bool IsTruncated => _isTruncated;

   /// <summary>Returns a read-only span of all recorded findings after validating <paramref name="expectedVersion"/>.</summary>
   public ReadOnlySpan<ValidationError> GetSpan(int expectedVersion)
   {
      ThrowIfStale(expectedVersion);
      return _items.AsSpan(0, _count);
   }

   /// <summary>Validates that <paramref name="expectedVersion"/> matches the active rental version.</summary>
   public void ThrowIfStale(int expectedVersion)
   {
      if (Volatile.Read(ref _version) != expectedVersion)
      {
         throw new ObjectDisposedException(nameof(PooledValidationResult), "This pooled validation result has already been disposed.");
      }
   }

   /// <summary>Appends a finding to the buffer.</summary>
   internal void Add(in ValidationError error, bool treatWarningsAsErrors)
   {
      if (_count == _items.Length)
      {
         Array.Resize(ref _items, _items.Length * 2);
      }

      _items[_count++] = error;

      if (error.Severity == ValidationSeverity.Error)
      {
         _hasBlockingErrors = true;
      }
      else if (error.Severity == ValidationSeverity.Warning)
      {
         _hasWarnings = true;

         if (treatWarningsAsErrors)
         {
            _hasBlockingErrors = true;
            _warningsPromotedToErrors = true;
         }
      }
   }

   /// <summary>Marks this buffer as truncated due to <c>MaxErrors</c>.</summary>
   internal void MarkTruncated()
      => _isTruncated = true;

   /// <summary>Atomically invalidates <paramref name="expectedVersion"/>, clears references, and returns this buffer to its owning pool.</summary>
   internal bool TryReturn(int expectedVersion)
   {
      if (expectedVersion <= 0)
      {
         return false;
      }

      var nextVersion = expectedVersion == int.MaxValue ? 1 : expectedVersion + 1;

      if (Interlocked.CompareExchange(ref _version, nextVersion, expectedVersion) != expectedVersion)
      {
         return false;
      }

      Reset();
      (_ownerPool ?? ValidationErrorPool.Shared).Return(this);
      return true;
   }

   private void Reset()
   {
      if (_count > 0)
      {
         Array.Clear(_items, 0, _count);
         _count = 0;
      }

      if (_items.Length > MaxRetainedCapacity)
      {
         _items = new ValidationError[DefaultCapacity];
      }

      _hasBlockingErrors = false;
      _hasWarnings = false;
      _warningsPromotedToErrors = false;
      _isTruncated = false;
   }
}
