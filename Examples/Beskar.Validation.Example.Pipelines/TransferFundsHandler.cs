using System.Globalization;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;

namespace Beskar.Validation.Example.Pipelines;

public sealed class TransferFundsHandler : ICommandHandler<TransferFundsCommand, PipelineResult<string>>
{
   public ValueTask<PipelineResult<string>> HandleAsync(
      TransferFundsCommand command,
      PipelineContext context,
      CancellationToken ct)
   {
      var receipt = $"TX:{command.TransferId.Value:N}:{command.Amount.ToString(CultureInfo.InvariantCulture)}:{command.Currency}";
      return ValueTask.FromResult(PipelineResult<string>.Ok(receipt));
   }
}
