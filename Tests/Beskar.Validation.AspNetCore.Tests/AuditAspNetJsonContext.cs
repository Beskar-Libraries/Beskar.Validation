using System.Text.Json.Serialization;

namespace Beskar.Validation.AspNetCore.Tests;

[JsonSerializable(typeof(WarningOnlyProfileDto))]
[JsonSerializable(typeof(FailFastAsyncDto))]
internal sealed partial class AuditAspNetJsonContext : JsonSerializerContext;
