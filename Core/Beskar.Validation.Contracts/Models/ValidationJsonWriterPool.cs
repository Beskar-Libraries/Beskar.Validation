using System.Buffers;
using System.Text.Json;
using Beskar.Memory.Pools;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Thread-safe pool of default-configured <see cref="Utf8JsonWriter"/> instances for zero-allocation RFC 7807 JSON streaming.
/// </summary>
internal static class ValidationJsonWriterPool
{
   private static readonly ObjectPool<Utf8JsonWriter> Pool = new(new ObjectPoolOptions<Utf8JsonWriter>
   {
      FactoryFunc = static () => new Utf8JsonWriter(NullBufferWriter.Instance),
      ReturnFunc = static writer =>
      {
         try
         {
            writer.Reset(NullBufferWriter.Instance);
            return true;
         }
         catch
         {
            // ignored
            return false;
         }
      },
      MaxSize = 64,
      InitialSize = 0
   });

   public static Utf8JsonWriter Rent(IBufferWriter<byte> destination)
   {
      var writer = Pool.Get(factoryFunc: null);
      writer.Reset(destination);
      return writer;
   }

   public static void Return(Utf8JsonWriter writer)
      => Pool.Return(writer);

   private sealed class NullBufferWriter : IBufferWriter<byte>
   {
      public static NullBufferWriter Instance { get; } = new();

      public void Advance(int count)
      {
      }

      public Memory<byte> GetMemory(int sizeHint = 0)
         => Memory<byte>.Empty;

      public Span<byte> GetSpan(int sizeHint = 0)
         => Span<byte>.Empty;
   }
}
