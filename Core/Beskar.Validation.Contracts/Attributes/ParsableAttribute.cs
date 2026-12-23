namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string can be parsed as <see cref="TargetType"/> via zero-allocation <see cref="ISpanParsable{TSelf}"/> (including <c>[TypeSafeId]</c> structs).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class ParsableAttribute(Type targetType) : ValidationRuleAttribute
{
   /// <summary>Target type implementing <see cref="ISpanParsable{TSelf}"/>.</summary>
   public Type TargetType { get; } = targetType;
}
