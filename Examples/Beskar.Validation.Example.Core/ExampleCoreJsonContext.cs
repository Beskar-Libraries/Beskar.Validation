using System.Text.Json.Serialization;

namespace Beskar.Validation.Example.Core;

[JsonSourceGenerationOptions(
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
[JsonSerializable(typeof(PatchAccountRequest))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
public sealed partial class ExampleCoreJsonContext : JsonSerializerContext;
