using System.ComponentModel.DataAnnotations;

namespace Beskar.Validation.Benchmarks;

public sealed record DataAnnotationsFlatDto
{
   [Required, StringLength(60, MinimumLength = 2)]
   public required string Name { get; init; }

   [Required, EmailAddress]
   public required string Email { get; init; }

   [Range(18, 120)]
   public int Age { get; init; }

   [Required, StringLength(2, MinimumLength = 2)]
   public required string Country { get; init; }
}
