using System.Text.Json.Serialization;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Json;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for NativeAOT serialization of <see cref="ValidationProblemDetails"/>.
/// </summary>
[JsonSourceGenerationOptions(
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ValidationProblemDetails))]
[JsonSerializable(typeof(ValidationProblemViolation))]
[JsonSerializable(typeof(ValidationProblemViolation[]))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
public sealed partial class ValidationProblemDetailsJsonContext : JsonSerializerContext;
