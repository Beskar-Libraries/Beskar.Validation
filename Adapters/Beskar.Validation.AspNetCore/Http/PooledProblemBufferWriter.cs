using System.Buffers;

namespace Beskar.Validation.AspNetCore.Http;

/// <summary>
/// ArrayPool-backed <see cref="IBufferWriter{T}"/> used to serialize RFC 7807 / RFC 9457 JSON frames without heap array allocations or direct writes to aborted pipes.
/// </summary>
internal sealed class PooledProblemBufferWriter : IBufferWriter<byte>, IDisposable
{
   private const int DefaultCapacity = 512;
   private const int MaxRetainedCapacity = 8192;

   private byte[]? _buffer;
   private int _index;

   public PooledProblemBufferWriter(int initialCapacity = DefaultCapacity)
      => _buffer = ArrayPool<byte>.Shared.Rent(initialCapacity);

   public ReadOnlySpan<byte> WrittenSpan => _buffer is null
      ? ReadOnlySpan<byte>.Empty
      : _buffer.AsSpan(0, _index);

   public void Advance(int count)
   {
      ArgumentOutOfRangeException.ThrowIfNegative(count);

      var buf = _buffer ?? throw new ObjectDisposedException(nameof(PooledProblemBufferWriter));

      if (count > buf.Length - _index)
      {
         throw new ArgumentOutOfRangeException(nameof(count));
      }

      _index += count;
   }

   public Memory<byte> GetMemory(int sizeHint = 0)
   {
      EnsureCapacity(sizeHint);
      return _buffer.AsMemory(_index);
   }

   public Span<byte> GetSpan(int sizeHint = 0)
   {
      EnsureCapacity(sizeHint);
      return _buffer.AsSpan(_index);
   }

   public void Reset()
   {
      _index = 0;

      if (_buffer is not null && _buffer.Length > MaxRetainedCapacity)
      {
         ArrayPool<byte>.Shared.Return(_buffer);
         _buffer = ArrayPool<byte>.Shared.Rent(DefaultCapacity);
      }
   }

   public void Dispose()
   {
      var buf = _buffer;

      if (buf is not null)
      {
         _buffer = null;
         _index = 0;
         ArrayPool<byte>.Shared.Return(buf);
      }
   }

   private void EnsureCapacity(int sizeHint)
   {
      var buf = _buffer ?? throw new ObjectDisposedException(nameof(PooledProblemBufferWriter));
      var required = Math.Max(sizeHint, 1);

      if (buf.Length - _index >= required)
      {
         return;
      }

      var newSize = Math.Max(buf.Length * 2, _index + required);
      var next = ArrayPool<byte>.Shared.Rent(newSize);
      buf.AsSpan(0, _index).CopyTo(next);
      ArrayPool<byte>.Shared.Return(buf);
      _buffer = next;
   }
}
