namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string contains only hexadecimal characters (<c>0-9</c>, <c>a-f</c>, <c>A-F</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class HexAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, requires an even number of hex digits.</summary>
   public bool RequireEvenLength { get; init; }

   /// <summary>When <see langword="true"/>, allows an optional leading <c>0x</c> or <c>0X</c> prefix.</summary>
   public bool AllowPrefix { get; init; }
}
