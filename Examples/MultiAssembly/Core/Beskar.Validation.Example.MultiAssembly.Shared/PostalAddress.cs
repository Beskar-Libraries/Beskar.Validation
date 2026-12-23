using Beskar.Validation.Contracts.Attributes;

namespace Shared.Domain;

[Validate]
public sealed partial record PostalAddress(
   [Required, Length(2, 100)] string Street,
   [Required, IsoCountryCode] string Country,
   [Required, AlphaNumeric, Length(3, 12)] string PostalCode);
