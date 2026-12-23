using System.Text.Json.Serialization;

namespace Beskar.Validation.AspNetCore.Tests;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(UpdateProfileDto))]
[JsonSerializable(typeof(AsyncEmailCheckDto))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
public sealed partial class AspNetJsonContext : JsonSerializerContext;
