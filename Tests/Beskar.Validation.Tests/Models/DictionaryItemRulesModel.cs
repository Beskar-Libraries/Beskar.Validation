using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class DictionaryItemRulesModel
{
   [ItemNotEmpty]
   [ItemLength(2, 16)]
   public Dictionary<string, string> Labels { get; init; } = [];

   [ItemEmail]
   public Dictionary<string, string> Contacts { get; init; } = [];

   [ItemRange(1, 100)]
   public Dictionary<string, int> Scores { get; init; } = [];
}
