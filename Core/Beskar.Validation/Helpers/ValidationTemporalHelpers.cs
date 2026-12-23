namespace Beskar.Validation.Helpers;

/// <summary>
/// Deterministic, <see cref="TimeProvider"/>-driven temporal validation helpers for dates, timestamps, windows, and ages.
/// </summary>
public static class ValidationTemporalHelpers
{
   /// <summary>Checks whether <paramref name="value"/> is in the past relative to <paramref name="timeProvider"/>.</summary>
   public static bool IsInPast(DateTimeOffset value, TimeProvider timeProvider, int toleranceSeconds)
      => value < AddSecondsClamped(timeProvider.GetUtcNow(), toleranceSeconds);

   /// <summary>Checks whether <paramref name="value"/> is in the past relative to <paramref name="timeProvider"/>.</summary>
   public static bool IsInPast(DateTime value, TimeProvider timeProvider, int toleranceSeconds)
      => ToUtcOffset(value) < AddSecondsClamped(timeProvider.GetUtcNow(), toleranceSeconds);

   /// <summary>Checks whether <paramref name="value"/> is strictly before today's UTC date.</summary>
   public static bool IsInPast(DateOnly value, TimeProvider timeProvider)
      => value < DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

   /// <summary>Checks whether <paramref name="value"/> is in the future relative to <paramref name="timeProvider"/>.</summary>
   public static bool IsInFuture(DateTimeOffset value, TimeProvider timeProvider, int toleranceSeconds)
      => value > AddSecondsClamped(timeProvider.GetUtcNow(), -(long)toleranceSeconds);

   /// <summary>Checks whether <paramref name="value"/> is in the future relative to <paramref name="timeProvider"/>.</summary>
   public static bool IsInFuture(DateTime value, TimeProvider timeProvider, int toleranceSeconds)
      => ToUtcOffset(value) > AddSecondsClamped(timeProvider.GetUtcNow(), -(long)toleranceSeconds);

   /// <summary>Checks whether <paramref name="value"/> is strictly after today's UTC date.</summary>
   public static bool IsInFuture(DateOnly value, TimeProvider timeProvider)
      => value > DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

   /// <summary>Checks whether <paramref name="value"/> falls within [<c>now - seconds</c>, <c>now</c>].</summary>
   public static bool IsWithinPast(DateTimeOffset value, TimeProvider timeProvider, long seconds)
   {
      if (seconds < 0)
      {
         return false;
      }

      var now = timeProvider.GetUtcNow();
      return value <= now && value >= AddSecondsClamped(now, -seconds);
   }

   /// <summary>Checks whether <paramref name="value"/> falls within [<c>now - seconds</c>, <c>now</c>].</summary>
   public static bool IsWithinPast(DateTime value, TimeProvider timeProvider, long seconds)
      => IsWithinPast(ToUtcOffset(value), timeProvider, seconds);

   /// <summary>Checks whether <paramref name="value"/> falls within [<c>now</c>, <c>now + seconds</c>].</summary>
   public static bool IsWithinFuture(DateTimeOffset value, TimeProvider timeProvider, long seconds)
   {
      if (seconds < 0)
      {
         return false;
      }

      var now = timeProvider.GetUtcNow();
      return value >= now && value <= AddSecondsClamped(now, seconds);
   }

   /// <summary>Checks whether <paramref name="value"/> falls within [<c>now</c>, <c>now + seconds</c>].</summary>
   public static bool IsWithinFuture(DateTime value, TimeProvider timeProvider, long seconds)
      => IsWithinFuture(ToUtcOffset(value), timeProvider, seconds);

   /// <summary>Checks whether a birth date satisfies at least <paramref name="minYears"/> full calendar years.</summary>
   public static bool MeetsMinAge(DateOnly birthDate, TimeProvider timeProvider, int minYears)
   {
      var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
      return birthDate <= today && ComputeAgeYears(birthDate, today) >= minYears;
   }

   /// <summary>Checks whether a birth timestamp satisfies at least <paramref name="minYears"/> full calendar years.</summary>
   public static bool MeetsMinAge(DateTime birthDate, TimeProvider timeProvider, int minYears)
      => MeetsMinAge(DateOnly.FromDateTime(ToUtcOffset(birthDate).UtcDateTime), timeProvider, minYears);

   /// <summary>Checks whether a birth timestamp satisfies at least <paramref name="minYears"/> full calendar years.</summary>
   public static bool MeetsMinAge(DateTimeOffset birthDate, TimeProvider timeProvider, int minYears)
      => MeetsMinAge(DateOnly.FromDateTime(birthDate.UtcDateTime), timeProvider, minYears);

   /// <summary>Checks whether a birth date does not exceed <paramref name="maxYears"/> full calendar years.</summary>
   public static bool MeetsMaxAge(DateOnly birthDate, TimeProvider timeProvider, int maxYears)
   {
      var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
      return birthDate <= today && ComputeAgeYears(birthDate, today) <= maxYears;
   }

   /// <summary>Checks whether a birth timestamp does not exceed <paramref name="maxYears"/> full calendar years.</summary>
   public static bool MeetsMaxAge(DateTime birthDate, TimeProvider timeProvider, int maxYears)
      => MeetsMaxAge(DateOnly.FromDateTime(ToUtcOffset(birthDate).UtcDateTime), timeProvider, maxYears);

   /// <summary>Checks whether a birth timestamp does not exceed <paramref name="maxYears"/> full calendar years.</summary>
   public static bool MeetsMaxAge(DateTimeOffset birthDate, TimeProvider timeProvider, int maxYears)
      => MeetsMaxAge(DateOnly.FromDateTime(birthDate.UtcDateTime), timeProvider, maxYears);

   private static DateTimeOffset AddSecondsClamped(DateTimeOffset value, long seconds)
   {
      var utc = value.ToUniversalTime();
      var maxDeltaTicks = DateTimeOffset.MaxValue.UtcTicks - utc.UtcTicks;
      var minDeltaTicks = DateTimeOffset.MinValue.UtcTicks - utc.UtcTicks;

      if (seconds > maxDeltaTicks / TimeSpan.TicksPerSecond)
      {
         return DateTimeOffset.MaxValue;
      }

      if (seconds < minDeltaTicks / TimeSpan.TicksPerSecond)
      {
         return DateTimeOffset.MinValue;
      }

      return utc.AddTicks(seconds * TimeSpan.TicksPerSecond);
   }

   private static DateTimeOffset ToUtcOffset(DateTime value)
      => value.Kind switch
      {
         DateTimeKind.Utc => new DateTimeOffset(value, TimeSpan.Zero),
         DateTimeKind.Local => new DateTimeOffset(value.ToUniversalTime(), TimeSpan.Zero),
         _ => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeSpan.Zero)
      };

   private static int ComputeAgeYears(DateOnly birthDate, DateOnly today)
   {
      var age = today.Year - birthDate.Year;

      if (today.Month < birthDate.Month || (today.Month == birthDate.Month && today.Day < birthDate.Day))
      {
         age--;
      }

      return age;
   }
}
