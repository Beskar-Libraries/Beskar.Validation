using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Example.MultiAssembly.Host;

[Validate]
public sealed partial record PatchHostConfigRequest
{
   [Range(1, 128)]
   public Patch<int> MaxWorkers { get; init; }
}
