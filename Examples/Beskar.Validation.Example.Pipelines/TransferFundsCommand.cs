using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Example.Pipelines;

[Validate]
public sealed partial record TransferFundsCommand(
   [ValidTypeSafeId] TransferId TransferId,
   [Required, Iban] string FromIban,
   [Required, Iban, NotEqualToProperty(nameof(FromIban))] string ToIban,
   [Range("0.01", "1000000.00"), PrecisionScale(9, 2)] decimal Amount,
   [Required, IsoCurrencyCode] string Currency)
   : ICommand<PipelineResult<string>>;
