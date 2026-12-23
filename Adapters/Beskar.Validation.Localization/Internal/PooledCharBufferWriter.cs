using System.Buffers;

namespace Beskar.Validation.Localization.Internal;

/// <summary>
/// ArrayPool-backed <see cref="IBufferWriter{T}"/> for zero-allocation message formatting via <c>ILocalizationFormatter.TryWrite</c>.
/// </summary>
internal sealed class PooledCharBufferWriter : IBufferWriter<char>, IDisposable
{
   private const int DefaultCapacity = 256;
   private const int MaxRetainedCapacity = 4096;

   private char[]? _buffer;
   private int _index;

   public PooledCharBufferWriter(int initialCapacity = DefaultCapacity)
      => _buffer = ArrayPool<char>.Shared.Rent(initialCapacity);

   public ReadOnlySpan<char> WrittenSpan => _buffer is null
      ? ReadOnlySpan<char>.Empty
      : _buffer.AsSpan(0, _index);

   public void Advance(int count)
   {
      ArgumentOutOfRangeException.ThrowIfNegative(count);

      var buf = _buffer ?? throw new ObjectDisposedException(nameof(PooledCharBufferWriter));

      if (count > buf.Length - _index)
      {
         throw new ArgumentOutOfRangeException(nameof(count));
      }

      _index += count;
   }

   public Memory<char> GetMemory(int sizeHint = 0)
   {
      EnsureCapacity(sizeHint);
      return _buffer.AsMemory(_index);
   }

   public Span<char> GetSpan(int sizeHint = 0)
   {
      EnsureCapacity(sizeHint);
      return _buffer.AsSpan(_index);
   }

   public void Reset()
   {
      _index = 0;

      if (_buffer is not null && _buffer.Length > MaxRetainedCapacity)
      {
         ArrayPool<char>.Shared.Return(_buffer);
         _buffer = ArrayPool<char>.Shared.Rent(DefaultCapacity);
      }
   }

   public void Dispose()
   {
      var buf = _buffer;

      if (buf is not null)
      {
         _buffer = null;
         _index = 0;
         ArrayPool<char>.Shared.Return(buf);
      }
   }

   private void EnsureCapacity(int sizeHint)
   {
      var buf = _buffer ?? throw new ObjectDisposedException(nameof(PooledCharBufferWriter));
      var required = Math.Max(sizeHint, 1);

      if (buf.Length - _index >= required)
      {
         return;
      }

      var newSize = Math.Max(buf.Length * 2, _index + required);
      var next = ArrayPool<char>.Shared.Rent(newSize);
      buf.AsSpan(0, _index).CopyTo(next);
      ArrayPool<char>.Shared.Return(buf);
      _buffer = next;
   }
}
