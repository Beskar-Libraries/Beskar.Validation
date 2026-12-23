using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.AspNetCore.Tests;

[Validate]
public readonly partial record struct StructBodyDto([property: Positive] int Count);
