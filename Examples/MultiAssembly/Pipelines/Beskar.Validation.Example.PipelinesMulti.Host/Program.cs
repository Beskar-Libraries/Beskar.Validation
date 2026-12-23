using Beskar.Pipelines;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.DependencyInjection;
using Beskar.Pipelines.Transports;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Example.PipelinesMulti.Host;
using Beskar.Validation.Generated;
using Beskar.Validation.Pipelines.DependencyInjection;
using Commerce.Billing;
using Commerce.Orders;
using Commerce.Shared;
using Microsoft.Extensions.DependencyInjection;

Console.WriteLine("=== Beskar.Validation.Pipelines Multi-Assembly Modular Monolith Example ===");
Console.WriteLine();

var eventLog = new CommerceEventLog();
var services = new ServiceCollection();

services.AddSingleton(eventLog);
services.AddSingleton<IBlockedCustomerChecker, InMemoryBlockedCustomerChecker>();

services
   .AddBeskarValidation()
   .AddCommerceSharedValidators()
   .AddCommerceOrdersValidators()
   .AddCommerceBillingValidators()
   .AddGeneratedValidators();

services
   .AddBeskarPipelines()
   .UseBeskarValidation()
   .AddCommerceOrdersPipelineHandlers()
   .AddCommerceBillingPipelineHandlers()
   .AddGeneratedPipelineHandlers();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
   ValidateOnBuild = true,
   ValidateScopes = true
});

await using var scope = provider.CreateAsyncScope();
var dispatcher = scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();

var hostOk = await dispatcher.SendAsync(new InspectSystemQuery("eu-central"), new InMemoryTransportContext());
Console.WriteLine($"1. Host query (valid) -> IsSuccess={hostOk.IsSuccess}, Value={hostOk.Value}");

var hostBad = await dispatcher.SendAsync(new InspectSystemQuery("INVALID REGION"), new InMemoryTransportContext());
Console.WriteLine($"2. Host query (invalid) -> IsFailure={hostBad.IsFailure}, Code={hostBad.Error.Code}, Message={hostBad.Error.Message}");

var orderId = new OrderId(Guid.CreateVersion7());
var validOrder = new PlaceOrderCommand(orderId, "din@beskar.dev", new MoneyAmount(499.90m, "EUR"), ["helmet", "pauldron"]);
var orderOk = await dispatcher.SendAsync(validOrder, new InMemoryTransportContext());
Console.WriteLine($"3. Commerce.Orders command (valid) -> IsSuccess={orderOk.IsSuccess}, Receipt={orderOk.Value}");

Console.WriteLine("4. Cross-assembly OrderPlacedEvent fan-out (Orders -> Orders + Billing):");

foreach (var entry in eventLog.Entries)
{
   Console.WriteLine($"   {entry}");
}

var syncBadOrder = new PlaceOrderCommand(OrderId.Empty, "not-an-email", new MoneyAmount(-5m, "EURO"), ["dup", "DUP"]);
var syncOrderFail = await dispatcher.SendAsync(syncBadOrder, new InMemoryTransportContext());
Console.WriteLine($"5. Commerce.Orders sync validation failure -> IsFailure={syncOrderFail.IsFailure}, Code={syncOrderFail.Error.Code}");
Console.WriteLine($"   Message={syncOrderFail.Error.Message}");

var asyncBadOrder = new PlaceOrderCommand(orderId, "blocked@pirates.example", new MoneyAmount(100m, "EUR"), ["blaster"]);
var asyncOrderFail = await dispatcher.SendAsync(asyncBadOrder, new InMemoryTransportContext());
Console.WriteLine($"6. Commerce.Orders async IAsyncCustomValidatable failure -> IsFailure={asyncOrderFail.IsFailure}, Code={asyncOrderFail.Error.Code}, Message={asyncOrderFail.Error.Message}");

var chargeOk = await dispatcher.SendAsync(
   new ChargeOrderCommand(orderId, "DE89 3704 0044 0532 0130 00", new MoneyAmount(499.90m, "EUR")),
   new InMemoryTransportContext());
Console.WriteLine($"7. Commerce.Billing command (valid) -> IsSuccess={chargeOk.IsSuccess}, Receipt={chargeOk.Value}");

var chargeFail = await dispatcher.SendAsync(
   new ChargeOrderCommand(OrderId.Empty, "INVALID-IBAN", new MoneyAmount(0m, "ZZZ")),
   new InMemoryTransportContext());
Console.WriteLine($"8. Commerce.Billing command (invalid) -> IsFailure={chargeFail.IsFailure}, Code={chargeFail.Error.Code}");
Console.WriteLine($"   Message={chargeFail.Error.Message}");
