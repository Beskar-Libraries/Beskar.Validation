using Beskar.Validation.Contracts.Attributes;

namespace Commerce.Shared;

[Validate]
public sealed partial record MoneyAmount(
   [Range("0.01", "1000000.00"), PrecisionScale(9, 2)] decimal Value,
   [Required, IsoCurrencyCode] string Currency);
