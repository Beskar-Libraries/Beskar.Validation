using System.Text.Json.Serialization;
using Catalog.Module;

namespace Beskar.Validation.Example.MultiAssembly.Host;

[JsonSourceGenerationOptions(
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PatchCatalogItemRequest))]
[JsonSerializable(typeof(PatchHostConfigRequest))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(int))]
public sealed partial class MultiAssemblyCoreJsonContext : JsonSerializerContext;
