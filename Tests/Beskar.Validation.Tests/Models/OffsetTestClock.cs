namespace Beskar.Validation.Tests.Models;

public sealed class OffsetTestClock(DateTimeOffset utcNow) : TimeProvider
{
   public override DateTimeOffset GetUtcNow()
      => utcNow;
}
