using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Benchmarks;

[Validate]
public sealed partial record BenchOrderCommand(
   [ValidTypeSafeId] BenchOrderId OrderId,
   [Required, Email] string Email,
   [DefinedEnum(DisallowZero = true)] BenchOrderStatus Status,
   [Required] BenchAddress Address,
   [NotEmpty, MaxLength(20), ValidateEach, UniqueItems(KeyProperty = nameof(BenchOrderLine.Sku))] BenchOrderLine[] Lines)
   : ICommand<PipelineResult<int>>;
