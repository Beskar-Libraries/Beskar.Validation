using System.Text.Json.Serialization;

namespace Beskar.Validation.Example.AspNetCore;

[JsonSourceGenerationOptions(
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CreateProductRequest))]
[JsonSerializable(typeof(PatchProductRequest))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(decimal))]
public sealed partial class AspNetExampleJsonContext : JsonSerializerContext;
