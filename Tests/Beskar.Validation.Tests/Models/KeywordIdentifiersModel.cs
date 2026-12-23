using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
[MutuallyExclusive(nameof(@event), nameof(@params))]
public sealed partial class KeywordIdentifiersModel
{
   [Required]
   [EqualToProperty(nameof(@class))]
   public string @default { get; init; } = string.Empty;

   [Required]
   public string @class { get; init; } = string.Empty;

   public string? @event { get; init; }

   public string? @params { get; init; }
}
