using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Benchmarks;

[Validate]
public sealed partial record BenchFlatDto(
   [Required, Length(2, 60)] string Name,
   [Required, Email] string Email,
   [Range(18, 120)] int Age,
   [Required, IsoCountryCode] string Country);
