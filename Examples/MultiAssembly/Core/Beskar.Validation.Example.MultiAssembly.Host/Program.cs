using System.Text.Json;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Example.MultiAssembly.Host;
using Beskar.Validation.Generated;
using Catalog.Module;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;

Console.WriteLine("=== Beskar.Validation Multi-Assembly Core Example ===");
Console.WriteLine();

var services = new ServiceCollection();

services
   .AddBeskarValidation()
   .AddSharedDomainValidators()
   .AddCatalogModuleValidators()
   .AddGeneratedValidators();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
   ValidateOnBuild = true,
   ValidateScopes = true
});

var hostValidator = provider.GetRequiredService<IValidator<HostProvisioningRequest>>();
var catalogValidator = provider.GetRequiredService<IValidator<CreateCatalogItemRequest>>();
var addressValidator = provider.GetRequiredService<IValidator<PostalAddress>>();
var patchValidator = provider.GetRequiredService<IValidator<PatchCatalogItemRequest>>();
var hostPatchValidator = provider.GetRequiredService<IValidator<PatchHostConfigRequest>>();

var validProvisioning = new HostProvisioningRequest(
   "eu-west.beskar.dev",
   new CreateCatalogItemRequest
   {
      CorrelationId = "req-2026-001",
      MerchantId = new MerchantId(Guid.CreateVersion7()),
      Sku = "beskar-pauldron",
      Status = ListingStatus.Published,
      UnitPrice = 349.95m,
      WarehouseAddress = new PostalAddress("14 Forge Way", "DE", "10115")
   },
   new PostalAddress("88 Guild Road", "US", "94107"));

using (var validRes = hostValidator.Validate(in validProvisioning))
{
   Console.WriteLine($"1. Valid cross-assembly graph (Host -> Catalog -> Shared): IsValid={validRes.IsValid}");
}

var invalidProvisioning = new HostProvisioningRequest(
   "localhost",
   new CreateCatalogItemRequest
   {
      CorrelationId = "bad id",
      MerchantId = MerchantId.Empty,
      Sku = "BAD SKU",
      Status = ListingStatus.Unknown,
      UnitPrice = 0m,
      WarehouseAddress = new PostalAddress("X", "ZZ", "!!")
   },
   new PostalAddress("A", "XX", "1"));

using (var invalidRes = hostValidator.Validate(in invalidProvisioning))
{
   Console.WriteLine($"2. Invalid cross-assembly graph (including inherited Shared base rule): IsValid={invalidRes.IsValid}, Errors={invalidRes.Count}");

   for (var i = 0; i < invalidRes.Errors.Length; i++)
   {
      ref readonly var err = ref invalidRes.Errors[i];
      Console.WriteLine($"   - {err.PropertyPath} ({err.Code}): {err.Message}");
   }
}

var directCatalogOk = catalogValidator.IsValid(validProvisioning.InitialItem);
var directAddressOk = addressValidator.IsValid(validProvisioning.BillingAddress);
Console.WriteLine($"3. Direct DI validators across modules: Catalog={directCatalogOk}, SharedAddress={directAddressOk}");

var internalNote = new InternalCatalogAuditNote("ok");
using (var internalRes = internalNote.Validate())
{
   Console.WriteLine($"4. InternalsVisibleTo type (zero extension collision): IsValid={internalRes.IsValid}, FirstError={internalRes.FirstError.Code}");
}

var jsonOptions = new JsonSerializerOptions
{
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

jsonOptions
   .AddCatalogModuleValidationJsonConverters()
   .AddGeneratedValidationJsonConverters();

var jsonCtx = new MultiAssemblyCoreJsonContext(jsonOptions);
var catalogPatch = JsonSerializer.Deserialize("{\"title\":\"Beskar Helmet\",\"summary\":null,\"unitPrice\":null}", jsonCtx.PatchCatalogItemRequest)!;
var hostPatch = JsonSerializer.Deserialize("{\"maxWorkers\":32}", jsonCtx.PatchHostConfigRequest)!;

using (var catPatchRes = patchValidator.Validate(in catalogPatch))
using (var hostPatchRes = hostPatchValidator.Validate(in hostPatch))
{
   Console.WriteLine($"5. Cross-assembly PATCH converters: CatalogPatchValid={catPatchRes.IsValid} (Error={catPatchRes.FirstError.PropertyPath}:{catPatchRes.FirstError.Code}), HostPatchValid={hostPatchRes.IsValid}");
}
