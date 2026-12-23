namespace Beskar.Validation.Pipelines.Tests;

public sealed class ShipmentCounter
{
   private int _count;

   public int Count => Volatile.Read(ref _count);

   public void Increment()
      => Interlocked.Increment(ref _count);
}
