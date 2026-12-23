namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a temporal value falls between <c>now - Seconds</c> and <c>now</c> using <c>TimeProvider</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class WithinPastAttribute(long seconds) : ValidationRuleAttribute
{
   /// <summary>Maximum permitted lookback window in seconds.</summary>
   public long Seconds { get; } = seconds;
}
