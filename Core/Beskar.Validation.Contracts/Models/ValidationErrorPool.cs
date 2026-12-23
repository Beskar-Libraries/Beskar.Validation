using Beskar.Memory.Pools;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Thread-safe pool of <see cref="ValidationErrorBuffer"/> instances backed by <c>Beskar.Memory.Pools.ObjectPool&lt;T&gt;</c>.
/// </summary>
public sealed class ValidationErrorPool
{
   /// <summary>Shared process-wide error buffer pool.</summary>
   public static ValidationErrorPool Shared { get; } = new(maxSize: 128);

   private readonly ObjectPool<ValidationErrorBuffer> _pool;

   /// <summary>Initializes a new <see cref="ValidationErrorPool"/> with the specified maximum retention size.</summary>
   public ValidationErrorPool(int maxSize = 128, int initialSize = 0)
   {
      ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSize);
      ArgumentOutOfRangeException.ThrowIfNegative(initialSize);

      _pool = new ObjectPool<ValidationErrorBuffer>(new ObjectPoolOptions<ValidationErrorBuffer>
      {
         FactoryFunc = () => new ValidationErrorBuffer(this),
         ReturnFunc = static _ => true,
         MaxSize = maxSize,
         InitialSize = Math.Min(initialSize, maxSize)
      });
   }

   /// <summary>Rents a clean <see cref="ValidationErrorBuffer"/> and outputs its active lease version token.</summary>
   public ValidationErrorBuffer Rent(out int version)
   {
      var buffer = _pool.Get(factoryFunc: null);
      version = buffer.Version;
      return buffer;
   }

   /// <summary>Atomically validates <paramref name="expectedVersion"/>, resets <paramref name="buffer"/>, and returns it to its owning pool.</summary>
   public bool Return(ValidationErrorBuffer buffer, int expectedVersion)
   {
      ArgumentNullException.ThrowIfNull(buffer);

      if (buffer.OwnerPool is not null && !ReferenceEquals(buffer.OwnerPool, this))
      {
         throw new ArgumentException("The supplied buffer does not belong to this pool.", nameof(buffer));
      }

      return buffer.TryReturn(expectedVersion);
   }

   /// <summary>Returns a reset buffer back to the pool.</summary>
   internal void Return(ValidationErrorBuffer buffer)
      => _pool.Return(buffer);
}
