using Beskar.Pipelines;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.DependencyInjection;
using Beskar.Pipelines.Transports;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Example.Pipelines;
using Beskar.Validation.Generated;
using Beskar.Validation.Pipelines.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services
   .AddBeskarValidation()
   .AddGeneratedValidators();

services
   .AddBeskarPipelines()
   .UseBeskarValidation()
   .AddGeneratedPipelineHandlers();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
   ValidateScopes = true,
   ValidateOnBuild = true
});

await using var scope = provider.CreateAsyncScope();
var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

var validTransfer = new TransferFundsCommand(
   new TransferId(Guid.CreateVersion7()),
   "DE89 3704 0044 0532 0130 00",
   "GB29 NWBK 6016 1331 9268 19",
   250.50m,
   "EUR");

var ok = await dispatcher.SendAsync(validTransfer, new InMemoryTransportContext());
Console.WriteLine($"1. Valid transfer -> IsSuccess={ok.IsSuccess}, Receipt={ok.Value}");

var invalidTransfer = new TransferFundsCommand(
   TransferId.Empty,
   "DE89 3704 0044 0532 0130 00",
   "DE89 3704 0044 0532 0130 00",
   -10m,
   "EURO");

var fail = await dispatcher.SendAsync(invalidTransfer, new InMemoryTransportContext());
Console.WriteLine($"2. Invalid transfer -> IsFailure={fail.IsFailure}, Kind={fail.Error.Kind}, Code={fail.Error.Code}");
Console.WriteLine($"   Message={fail.Error.Message}");
