namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that every character in a string is 7-bit ASCII (0x00-0x7F, or printable 0x20-0x7E when <see cref="PrintableOnly"/> is enabled).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class AsciiAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, permits only printable ASCII characters (0x20-0x7E).</summary>
   public bool PrintableOnly { get; init; }
}
