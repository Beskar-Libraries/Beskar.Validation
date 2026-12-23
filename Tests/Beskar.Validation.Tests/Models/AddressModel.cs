using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record AddressModel(
   [Required, Length(2, 80)] string Street,
   [Required, IsoCountryCode] string Country,
   [Required, AlphaNumeric, Length(3, 12)] string PostalCode);
