using System.Text.Json.Serialization;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[JsonSourceGenerationOptions(
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
[JsonSerializable(typeof(PatchCustomerRequest))]
[JsonSerializable(typeof(AddressModel))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(OrderId))]
[JsonSerializable(typeof(TenantId))]
public sealed partial class PatchCustomerJsonContext : JsonSerializerContext;
