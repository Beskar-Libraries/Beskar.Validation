using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class TemporalModel
{
   [InPast(ToleranceSeconds = 5)]
   public DateTimeOffset? CreatedAt { get; set; }

   [InFuture(ToleranceSeconds = 5)]
   public DateTimeOffset? ExpiresAt { get; set; }

   [WithinPast(3600)]
   public DateTimeOffset? RecentEvent { get; set; }

   [WithinFuture(3600)]
   public DateTimeOffset? UpcomingEvent { get; set; }

   [MinAge(18), MaxAge(120)]
   public DateOnly? BirthDate { get; set; }

   [Range("00:00:05", "01:00:00")]
   public TimeSpan? Timeout { get; set; }
}
