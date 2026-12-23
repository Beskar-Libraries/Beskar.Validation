namespace Beskar.Validation.Tests.Models;

public sealed class TestClock(DateTimeOffset utcNow) : TimeProvider
{
   private DateTimeOffset _utcNow = utcNow;

   public void Advance(TimeSpan delta)
      => _utcNow = _utcNow.Add(delta);

   public override DateTimeOffset GetUtcNow()
      => _utcNow;
}
