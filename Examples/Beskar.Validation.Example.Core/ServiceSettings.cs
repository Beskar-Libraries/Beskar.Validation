using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Example.Core;

[Validate]
public sealed partial class ServiceSettings
{
   [Required, Url(UriConstraintKind.HttpsOnly)]
   public string Endpoint { get; set; } = string.Empty;

   [Range(1, 64)]
   public int Workers { get; set; }
}
