using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.AspNetCore.Tests;

[Validate]
public sealed partial record UpdateProfileDto
{
   [NotEmpty, Length(2, 40)]
   public Patch<string> DisplayName { get; init; }

   [Email]
   public Patch<string?> Email { get; init; }

   [Range(13, 120)]
   public Patch<int> Age { get; init; }
}
