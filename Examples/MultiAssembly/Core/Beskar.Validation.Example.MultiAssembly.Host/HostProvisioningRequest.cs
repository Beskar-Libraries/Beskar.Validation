using Beskar.Validation.Contracts.Attributes;
using Catalog.Module;
using Shared.Domain;

namespace Beskar.Validation.Example.MultiAssembly.Host;

[Validate]
public sealed partial record HostProvisioningRequest(
   [Required, Hostname(RequireDot = true)] string RegionHost,
   [Required] CreateCatalogItemRequest InitialItem,
   [Required] PostalAddress BillingAddress);
