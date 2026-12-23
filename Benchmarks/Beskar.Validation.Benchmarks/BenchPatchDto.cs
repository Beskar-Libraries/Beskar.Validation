using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Benchmarks;

[Validate]
public sealed partial record BenchPatchDto
{
   [NotEmpty, Length(2, 60)]
   public Patch<string> DisplayName { get; init; }

   [Email]
   public Patch<string?> BackupEmail { get; init; }

   [Range(1, 120)]
   public Patch<int> Age { get; init; }
}
