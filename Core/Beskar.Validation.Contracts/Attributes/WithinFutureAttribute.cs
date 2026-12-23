namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a temporal value falls between <c>now</c> and <c>now + Seconds</c> using <c>TimeProvider</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class WithinFutureAttribute(long seconds) : ValidationRuleAttribute
{
   /// <summary>Maximum permitted lookahead window in seconds.</summary>
   public long Seconds { get; } = seconds;
}
