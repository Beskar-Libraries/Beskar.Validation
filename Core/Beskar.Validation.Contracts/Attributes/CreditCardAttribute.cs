using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates a payment card number with zero-allocation Luhn checksum and network prefix verification; always redacts attempted values.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class CreditCardAttribute(CreditCardNetwork network = CreditCardNetwork.Any) : ValidationRuleAttribute
{
   /// <summary>Optional card network constraint.</summary>
   public CreditCardNetwork Network { get; } = network;

   /// <summary>When <see langword="true"/> (default), ignores spaces and hyphens when computing the Luhn checksum.</summary>
   public bool AllowSeparators { get; init; } = true;
}
