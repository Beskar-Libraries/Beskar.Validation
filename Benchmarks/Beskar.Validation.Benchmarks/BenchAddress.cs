using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Benchmarks;

[Validate]
public sealed partial record BenchAddress(
   [Required, Length(2, 80)] string Street,
   [Required, IsoCountryCode] string Country,
   [Required, AlphaNumeric, Length(3, 12)] string PostalCode);
