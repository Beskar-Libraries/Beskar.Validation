using System.Collections.Immutable;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class HardenedEdgeCaseModel
{
   [Range(0d, 100d)]
   public double Score { get; init; } = 50d;

   [Positive]
   public float Gain { get; init; } = 1f;

   [AllowedValues(1, 2, 5)]
   public decimal Tier { get; init; } = 1m;

   [AllowedValues(10, 20)]
   public long Bucket { get; init; } = 10L;

   [AllowedValues(1, 2)]
   public byte Level { get; init; } = 1;

   [EqualToProperty(nameof(OptionalDate))]
   public DateOnly TargetDate { get; init; } = new(2026, 6, 15);

   public DateOnly? OptionalDate { get; init; } = new(2026, 6, 15);

   [EqualToProperty(nameof(PatchedCode))]
   public string ExpectedCode { get; init; } = "ABC";

   public Patch<string> PatchedCode { get; init; }

   [Required]
   public Patch<string> RequiredPatchName { get; init; } = Patch<string>.Of("Mando");

   [UniqueItems(KeyProperty = nameof(SkuEntry.Sku), IgnoreCase = true)]
   public List<SkuEntry?> NullableLines { get; init; } = [];

   [UniqueItems(KeyProperty = nameof(SkuEntry.Sku))]
   public ReadOnlyMemory<SkuEntry> MemoryLines { get; init; }

   [MinLength(1)]
   public ImmutableArray<string> ImmutableTags { get; init; } = ["core"];
}
