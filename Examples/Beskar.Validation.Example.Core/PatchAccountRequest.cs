using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Example.Core;

[Validate]
public sealed partial record PatchAccountRequest
{
   [NotEmpty, Length(2, 60)]
   public Patch<string> DisplayName { get; init; }

   [Email]
   public Patch<string?> BackupEmail { get; init; }

   [Range(1, 1000)]
   public Patch<int> SeatLimit { get; init; }
}
