using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Example.Core;

[Validate]
public sealed partial record ShippingAddress(
   [Required, Length(2, 100)] string Street,
   [Required, IsoCountryCode] string Country,
   [Required, AlphaNumeric, Length(3, 12)] string PostalCode);
