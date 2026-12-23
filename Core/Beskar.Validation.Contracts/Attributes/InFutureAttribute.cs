namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a <see cref="DateTime"/>, <see cref="DateTimeOffset"/>, or <see cref="DateOnly"/> lies in the future relative to <c>TimeProvider.GetUtcNow()</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class InFutureAttribute : ValidationRuleAttribute
{
   /// <summary>Optional clock-skew grace tolerance in seconds (defaults to 0).</summary>
   public int ToleranceSeconds { get; init; }
}
