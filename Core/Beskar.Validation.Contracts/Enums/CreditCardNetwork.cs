using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Supported payment card networks for Luhn and prefix validation.
/// </summary>
[FastEnum]
public enum CreditCardNetwork : byte
{
   /// <summary>Accepts any Luhn-valid card number between 13 and 19 digits.</summary>
   Any = 0,

   /// <summary>Visa (prefix 4, length 13, 16, or 19).</summary>
   Visa = 1,

   /// <summary>Mastercard (prefix 51-55 or 2221-2720, length 16).</summary>
   Mastercard = 2,

   /// <summary>American Express (prefix 34 or 37, length 15).</summary>
   Amex = 3,

   /// <summary>Discover (prefix 6011, 65, 644-649, or 622126-622925, length 16 or 19).</summary>
   Discover = 4
}
