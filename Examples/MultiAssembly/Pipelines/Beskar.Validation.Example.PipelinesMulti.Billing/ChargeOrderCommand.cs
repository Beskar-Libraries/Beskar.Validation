using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Validation.Contracts.Attributes;
using Commerce.Shared;

namespace Commerce.Billing;

[Validate]
public sealed partial record ChargeOrderCommand(
   [ValidTypeSafeId] OrderId OrderId,
   [Required, Iban] string CustomerIban,
   [Required] MoneyAmount Amount)
   : ICommand<PipelineResult<string>>;
