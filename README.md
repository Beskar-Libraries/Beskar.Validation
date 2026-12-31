<p align="center">
   <img src="https://raw.githubusercontent.com/Beskar-Libraries/Beskar.Validation/main/Resources/banner.png" alt="Beskar.Validation" width="100%" />
</p>
<p align="center">
   Fast, <code>.NET 11</code> native, compile-time source-generated input &amp; domain validation engine.<br/>
   Built for modern <code>C#</code> with 92 declarative attributes, zero-allocation happy-path execution, tri-state <code>Patch&lt;T&gt;</code> &amp; <code>Optional&lt;T&gt;</code> PATCH semantics, pooled RFC 7807 / RFC 9457 streaming JSON, <code>IOptions&lt;T&gt;</code> validation, native <code>Beskar.Memory</code> (<code>[TypeSafeId]</code>, <code>[FastEnum]</code>, <code>Result&lt;T, E&gt;</code>), and optional <code>Beskar.Pipelines</code>, <code>Beskar.Localization</code> &amp; ASP.NET Core adapters.<br/>
   Zero reflection and NativeAOT-ready from flat DTOs to multi-assembly modular monoliths.<br/><br/>
   <a href="#about">About</a>
   ·
   <a href="#nuget-packages-overview">NuGet Packages</a>
   ·
   <a href="#quick-start">Quick Start</a>
   ·
   <a href="#roslyn-source-generator">Source Generator</a>
   ·
   <a href="#validation-attributes-overview">Attributes</a>
   ·
   <a href="#examples">Examples</a>
   ·
   <a href="#documentation">Documentation</a>
   ·
   <a href="#performance-benchmarks">Performance</a>
</p>
<br/>

---
<br/>

![.NET 11](https://img.shields.io/badge/.NET-11.0-blueviolet)
![Code Poetry](https://img.shields.io/badge/code-is_poetry-orange)
![Issues](https://img.shields.io/github/issues/Beskar-Libraries/Beskar.Validation)
![Repo Size](https://img.shields.io/github/repo-size/Beskar-Libraries/Beskar.Validation.svg)
[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-red.svg)](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/LICENSE.md)

## About

- Built for **.NET 11**, NativeAOT-ready, and 100% reflection-free on both valid and invalid paths.
- **Fast**: `45 ns` (`0 B`) flat DTO validation (**12.7x faster** than `DataAnnotations` at `574 ns` / `2,312 B`), `21 ns` (`0 B`) tri-state `Patch<T>`, `176 ns` (`0 B`) deep nested graphs with 5 collection items + `[TypeSafeId]` + `[FastEnum]` + `[UniqueItems]`, `526 ns` (`0 B`) full invalid validation + streaming RFC 7807 / RFC 9457 JSON, and `422 ns` (`0 B`) end-to-end `Beskar.Pipelines` dispatch.
- **Compile-time validated**: `Beskar.Validation.Generator` emits `IStaticValidatable<T>` implementations, compiled `[Pattern]` regexes with ReDoS timeouts, closed-generic NativeAOT DI registrations, and tri-state `System.Text.Json` converters, while catching misconfigured rules at compile time via diagnostics **`BV0001`-`BV0014`**.
- **Enterprise-grade rule catalog**: 92 attributes spanning presence, `Patch<T>`/`Optional<T>`, length (`Utf16Chars`/`Utf8Bytes`/`UnicodeRunes`), numeric/decimal precision & step, SSRF-hardened URL/IP, linear-time email/hostname/phone, Luhn credit card, ISO 13616 IBAN, ISO 3166/4217/BCP-47, temporal/age (`TimeProvider`-driven), cross-field comparisons/groups, nested objects/collections/dictionaries, and custom rules.
- **Native Beskar ecosystem fit**: First-class support for `[TypeSafeId]`, `[FastEnum]`, and `Result<T, E>` / `VoidResult<E>` from `Beskar.Memory`, plus optional adapters for `Beskar.Pipelines`, `Beskar.Localization` (CLDR plurals, JSON/PO catalogs, per-tenant overrides), and ASP.NET Core.

---

## NuGet Packages Overview

| Package / Project | Description | NuGet Link |
| :--- | :--- | :--- |
| **Beskar.Validation** | Core validation engine, zero-allocation span/network/financial/temporal helpers, `StaticValidator<T>`, `CompositeAsyncValidator<T>`, `DictionaryValidationLocalizer`, `Patch<T>`/`Optional<T>` JSON converters, `IOptions<T>.ValidateBeskar()`, and bundled Roslyn source generator. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Validation.svg)](https://www.nuget.org/packages/Beskar.Validation/) |
| **Beskar.Validation.Contracts** | Lightweight zero-reflection contracts: all 92 declarative attributes, `IStaticValidatable<T>`, `IValidator<T>`, `IAsyncValidator<T>`, `Patch<T>`, `Optional<T>`, `ValidationContext`, `PooledValidationResult`, `ValidationFailure`, and RFC 7807 / RFC 9457 `ValidationProblemDetails`. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Validation.Contracts.svg)](https://www.nuget.org/packages/Beskar.Validation.Contracts/) |
| **Beskar.Validation.Pipelines** | Compile-time conditional pre-handler stages (`BeskarValidationStage` at order `315` and `BeskarAsyncValidationStage` at order `316`) for `Beskar.Pipelines`, with `SuppressRetry` and `PipelineContext` failure capture. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Validation.Pipelines.svg)](https://www.nuget.org/packages/Beskar.Validation.Pipelines/) |
| **Beskar.Validation.AspNetCore** | Zero-reflection HTTP edge adapter: Minimal API `.WithBeskarValidation<T>()` endpoint/group filters, `HttpContext.TryReadAndValidateJsonAsync<T>()`, pooled RFC 7807 / RFC 9457 `PipeWriter` streaming, `ValidationResults.Problem(...)`, and RFC 9110 `Accept-Language` negotiation. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Validation.AspNetCore.svg)](https://www.nuget.org/packages/Beskar.Validation.AspNetCore/) |
| **Beskar.Validation.Localization** | `Beskar.Localization` adapter bridging `IValidationLocalizer` to compile-time JSON/PO catalogs, CLDR TR35 plurals, localized field display names, ambient locale context, pseudo-locales, and per-tenant runtime overrides. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Validation.Localization.svg)](https://www.nuget.org/packages/Beskar.Validation.Localization/) |

---

## Quick Start

### 1. Declare Validated Models & Tri-State PATCH DTOs

```csharp
using Beskar.Memory.Code.EnumGenerator.Attributes;
using Beskar.Memory.Code.TypeIdGenerator.Attributes;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

[TypeSafeId]
public readonly partial record struct CustomerId(Guid Value);

[FastEnum]
public enum AccountTier { Unknown = 0, Starter = 1, Pro = 2, Enterprise = 3 }

[Validate]
public sealed partial record ShippingAddress(
   [Required, Length(2, 100)] string Street,
   [Required, IsoCountryCode] string Country,
   [Required, AlphaNumeric, Length(3, 12)] string PostalCode);

[Validate]
public sealed partial record CreateAccountCommand(
   [ValidTypeSafeId] CustomerId CustomerId,
   [Required, Email] string Email,
   [DefinedEnum(DisallowZero = true)] AccountTier Tier,
   [Required] ShippingAddress Address,
   [ItemNotEmpty, ItemLength(2, 20), UniqueItems(IgnoreCase = true)] string[] Tags);

[Validate]
public sealed partial record PatchAccountRequest
{
   [NotEmpty, Length(2, 60)]
   public Patch<string> DisplayName { get; init; }

   [Email]
   public Patch<string?> BackupEmail { get; init; }

   [Range(1, 1000)]
   public Patch<int> SeatLimit { get; init; }
}
```

### 2. Validate Directly, Emit RFC 7807 JSON, or Validate `IOptions<T>`

```csharp
using Beskar.Validation.Engine;
using Beskar.Validation.Options;

// Zero-allocation happy path into Beskar.Memory Result<T, ValidationFailure>
var result = command.ValidateToResult();

// Or pooled validation with direct RFC 7807 / RFC 9457 UTF-8 streaming (0 B allocated)
using var pooled = command.Validate();

if (pooled.IsInvalid)
{
   pooled.WriteProblemDetailsJson(bufferWriter, new ValidationProblemOptions
   {
      Status = 422,
      Instance = "/api/accounts",
      IncludeViolations = true
   });
}

// Zero-reflection IOptions<T> startup validation
builder.Services.AddOptions<ServiceSettings>()
   .BindConfiguration("Service")
   .ValidateBeskar()
   .ValidateOnStart();
```

### 3. Wire DI, `Beskar.Pipelines`, or ASP.NET Core

```csharp
// Core DI & JSON converters (multi-assembly safe)
builder.Services
   .AddBeskarValidation()
   .AddGeneratedValidators();

// Optional Beskar.Pipelines pre-handler stages (orders 315 & 316)
builder.Services
   .AddBeskarPipelines()
   .UseBeskarValidation()
   .AddGeneratedPipelineHandlers();

// Optional ASP.NET Core Minimal APIs & tri-state PATCH binding
builder.Services.ConfigureHttpJsonOptions(o =>
{
   o.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default);
   o.SerializerOptions.AddGeneratedValidationJsonConverters();
});

builder.Services.AddBeskarAspNetValidation(o => o.DefaultStatusCode = StatusCodes.Status422UnprocessableEntity);

app.MapPost("/api/accounts", (CreateAccountCommand cmd) => Results.Created($"/api/accounts/{cmd.CustomerId}", cmd))
   .WithBeskarValidation<CreateAccountCommand>();
```

---

## Roslyn Source Generator

`Beskar.Validation.Generator` targets `netstandard2.0` (self-contained, strictly incremental, zero unpackaged runtime dependencies) and runs automatically when you reference `Beskar.Validation` (or transitively via `Beskar.Validation.Pipelines` / `Beskar.Validation.AspNetCore`).

For your assembly it generates:
- **Partial `IStaticValidatable<T>` implementation** (`public static void Validate(in T instance, ref ValidationContext context)` + instance `Validate(ref ValidationContext)` with virtual/override inheritance support across assemblies).
- **Pre-compiled `[Pattern]` regex fields** with explicit ReDoS match timeouts (`RegexOptions.NonBacktracking` supported without incompatible flags).
- **`Add<Module>Validators()` / `Add<Module>ValidationJsonConverters()`** (derived from `<AssemblyName>` or overridden via `[assembly: ValidationModule("Catalog")]`, plus internal `AddGeneratedValidators()` / `AddGeneratedValidationJsonConverters()` aliases disambiguated across `[InternalsVisibleTo]` boundaries via `[OverloadResolutionPriority]` and isolated internal namespaces).
- **Compile-time diagnostics `BV0001`-`BV0014`** catching non-partial types, unsupported type kinds, inapplicable rules, invalid rule configs, missing/incompatible cross-field targets, invalid `When`/`Unless` conditions, invalid `[CustomRule]` signatures, invalid `[Parsable]` types, invalid regexes, missing `[UniqueItems(KeyProperty)]`, bound literal parse/overflow errors, non-validatable nested types, file-local/inaccessible containers, and invalid cross-field groups.

---

## Validation Attributes Overview

All **92 attributes** (every rule inherits shared `Code`, `Message`, `Severity`, `RuleSet`, `When`, and `Unless` properties from `ValidationRuleAttribute`) are documented in full in the [Complete Validation Attributes Reference](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Core/Validation-Attributes-Reference.md):

| Category | Attributes |
| :--- | :--- |
| **Type, Assembly & Metadata** | `[Validate]`, `[ValidationModule]`, `[ValidationName]`, `[Sensitive]`, `[SkipValidation]`, `[AllowExplicitNull]`, `ValidationRuleAttribute` |
| **Presence & Tri-State PATCH** | `[Required]`, `[NotNull]`, `[NotEmpty]`, `[NotDefault]`, `[MustBeSpecified]`, `[DisallowExplicitNull]` |
| **Length & Sizing** | `[Length]`, `[MinLength]`, `[MaxLength]`, `[ExactLength]` (`Utf16Chars`, `Utf8Bytes`, `UnicodeRunes`, and collections) |
| **Numeric, Sign & Precision** | `[Range]`, `[Min]`, `[Max]`, `[GreaterThan]`, `[LessThan]`, `[Positive]`, `[NonNegative]`, `[Negative]`, `[NonPositive]`, `[Finite]`, `[PrecisionScale]`, `[MultipleOf]` |
| **Strings & Character Classes** | `[Ascii]`, `[Alpha]`, `[AlphaNumeric]`, `[DigitsOnly]`, `[NoWhitespace]`, `[NoControlChars]`, `[Trimmed]`, `[StartsWith]`, `[EndsWith]`, `[Contains]`, `[DoesNotContain]`, `[Pattern]`, `[Slug]`, `[SemVer]` |
| **Network, Identity & Formats** | `[Email]`, `[Url]`, `[IpAddress]`, `[Hostname]`, `[PhoneNumber]`, `[IsoCountryCode]`, `[IsoCurrencyCode]`, `[Bcp47Language]`, `[GuidFormat]`, `[Base64]`, `[Base64Url]`, `[Hex]`, `[JsonString]` |
| **Financial & Payment** | `[CreditCard]`, `[Iban]` |
| **Sets, Parsing & Beskar.Memory** | `[AllowedValues]`, `[DisallowedValues]`, `[Parsable]`, `[DefinedEnum]`, `[ValidTypeSafeId]` |
| **Temporal & Age (`TimeProvider`)** | `[InPast]`, `[InFuture]`, `[WithinPast]`, `[WithinFuture]`, `[MinAge]`, `[MaxAge]` |
| **Cross-Field & Conditional** | `[EqualToProperty]`, `[NotEqualToProperty]`, `[GreaterThanProperty]`, `[GreaterThanOrEqualToProperty]`, `[LessThanProperty]`, `[LessThanOrEqualToProperty]`, `[RequiredIf]`, `[RequiredUnless]`, `[ProhibitedIf]` |
| **Cross-Field Groups** | `[MutuallyExclusive]`, `[AtLeastOneRequired]`, `[AllOrNone]` |
| **Nested & Collection Items** | `[ValidateNested]`, `[ValidateEach]`, `[UniqueItems]`, `[ItemNotNull]`, `[ItemNotEmpty]`, `[ItemLength]`, `[ItemRange]`, `[ItemEmail]`, `[ItemDefinedEnum]`, `[ItemValidTypeSafeId]` |
| **Custom Rules** | `[CustomRule]` (plus `ICustomValidatable` & `IAsyncCustomValidatable`) |

---

## Examples

Runnable end-to-end samples live in [`Examples/`](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples):

- [**Core**](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples/Beskar.Validation.Example.Core): `[TypeSafeId]`, `[FastEnum]`, nested objects, collection rules, `ValidateToResult()`, localized German RFC 7807 / RFC 9457 JSON, `Patch<T>` tri-state JSON deserialization, and `IOptions<T>.ValidateBeskar()`.
- [**Pipelines**](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples/Beskar.Validation.Example.Pipelines): `TransferFundsCommand` (`[ValidTypeSafeId]`, `[Iban]`, `[NotEqualToProperty]`, `[Range]`, `[PrecisionScale]`, `[IsoCurrencyCode]`) running through `Beskar.Pipelines` with zero-allocation pre-handler validation.
- [**ASP.NET Core**](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples/Beskar.Validation.Example.AspNetCore): NativeAOT-ready `WebApplication.CreateSlimBuilder` server demonstrating `.WithBeskarValidation<T>()` endpoint filters and `HttpContext.TryReadAndValidateJsonAsync<T>()` for `POST` and tri-state `PATCH` endpoints.
- [**Beskar.Localization**](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples/Beskar.Validation.Example.Localization): Compile-time JSON catalogs (`en`, `de`, `pl`), CLDR 4-form Polish plurals, localized field display names, ambient `ILocalizationContextAccessor` per-tenant overrides, and `qps-ploc` pseudo-localization.
- [**Multi-Assembly Core**](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples/MultiAssembly/Core): Three-project solution (`Shared.Domain`, `Catalog.Module`, `Host`) proving cross-assembly `[Validate]` base-class inheritance, 3-layer nested graphs, `[InternalsVisibleTo]` zero-collision disambiguation, and cross-assembly `Patch<T>` JSON converter composition.
- [**Multi-Assembly Pipelines**](https://github.com/Beskar-Libraries/Beskar.Validation/tree/main/Examples/MultiAssembly/Pipelines): Four-project modular monolith (`Commerce.Shared`, `Commerce.Orders`, `Commerce.Billing`, `Host`) demonstrating sync (`315`) and async (`316`, DI-backed `IAsyncCustomValidatable`) validation stages across encapsulated `internal` module handlers and cross-assembly event fan-out.

---

## Documentation

Detailed reference guides live in [`Documentation/`](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/README.md):

- **Core Guides**
  - [Complete Validation Attributes Reference (All 92 Attributes)](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Core/Validation-Attributes-Reference.md)
  - [Engine, DI, Multi-Assembly & Source Generator](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Core/Engine-And-Source-Generator.md)
  - [Patch&lt;T&gt;, Optional&lt;T&gt;, Localization & RFC 7807 / RFC 9457](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Core/Patch-Optional-And-Rfc7807.md)
  - [Security Hardening & NativeAOT](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Core/Security-And-NativeAOT.md)
- **Adapter Guides**
  - [Beskar.Pipelines (`Beskar.Validation.Pipelines`)](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Adapters/Pipelines.md)
  - [ASP.NET Core (`Beskar.Validation.AspNetCore`)](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Adapters/AspNetCore.md)
  - [Beskar.Localization (`Beskar.Validation.Localization`)](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/Documentation/Adapters/Localization.md)

---

## Performance Benchmarks

Engineered for stack-allocated `[InlineArray(16)]` path traversal, lazily rented error pools, pooled `Utf8JsonWriter` streaming, and zero heap allocations on valid and invalid pooled paths.

> [!NOTE]
> **Reference Machine:**
> CPU: AMD Ryzen 9 9950X3D2 (16 cores / 32 threads),
> Memory: 64 GB DDR5,
> Runtime: `.NET 11.0.0` (`X64 RyuJIT x86-64-v4`)
>
> **Method:** BenchmarkDotNet `v0.16.0-preview.2` `ShortRun` (`[MemoryDiagnoser]`).
> **Reproduce:** Run `dotnet run -c Release --project Benchmarks/Beskar.Validation.Benchmarks`.

| Operation | Mean | Ratio | Allocated | Alloc Ratio |
| :--- | ---: | ---: | ---: | ---: |
| **`DataAnnotations` Valid Flat DTO** *(Baseline)* | 573.87 ns | 1.00 | 2,312 B | 1.00 |
| **`Beskar.Validation` Valid Flat (`Validate()` pooled)** | **45.31 ns** | **0.08** | **0 B** | **0.00** |
| **`Beskar.Validation` Valid Flat (`IsValid()`)** | **48.05 ns** | **0.08** | **0 B** | **0.00** |
| **`Beskar.Validation` Valid Flat (`ValidateToResult()`)** | **45.91 ns** | **0.08** | **0 B** | **0.00** |
| **`Beskar.Validation` Valid Deep Nested Order** *(address + 5 lines + `[TypeSafeId]` + `[FastEnum]` + `[UniqueItems]`)* | **175.93 ns** | **0.31** | **0 B** | **0.00** |
| **`Beskar.Validation` Valid Tri-State `Patch<T>`** | **21.33 ns** | **0.04** | **0 B** | **0.00** |
| **`DataAnnotations` Invalid Flat DTO** | 947.56 ns | 1.65 | 3,128 B | 1.35 |
| **`Beskar.Validation` Invalid Flat + Streaming RFC 7807 JSON** | **525.62 ns** | **0.92** | **0 B** | **0.00** |
| **`Beskar.Validation` Invalid Flat (`IsValid()`)** | **14.50 ns** | **0.03** | **0 B** | **0.00** |
| **`Beskar.Pipelines` Valid Order** *(dispatch + validation stage + handler)* | **421.84 ns** | **0.74** | **0 B** | **0.00** |
| **`Beskar.Pipelines` Invalid Order Short-Circuit** *(validation stage + `ValidationFailure`)* | **555.98 ns** | **0.97** | 904 B | 0.39 |

---

## Key Aspects

- **Stack-Only Path Traversal**: `ValidationContext` is a `ref struct` holding a `[InlineArray(16)] ValidationPathStack` directly on the stack; nested paths like `Lines[2].UnitPrice` are only materialized if an error occurs.
- **Zero-Allocation Streaming RFC 7807 / RFC 9457**: `PooledValidationResult.WriteProblemDetailsJson` reuses pooled `Utf8JsonWriter` instances and writes grouped `errors` plus RFC 9457 `violations` directly into any `IBufferWriter<byte>` with `0 B` heap allocation.
- **Security First**: ReDoS match timeouts + `RegexOptions.NonBacktracking`, SSRF URL/IP defenses (RFC 6890 IPv4/IPv6 ranges, embedded IPv4 loopback, IDN/localhost/trailing-dot/zone-ID/backslash rejection), fail-closed IEEE-754 `NaN` bounds, automatic `[CreditCard]` / `[Sensitive]` redaction, and `MaxErrors` / `MaxDepth` DoS budgets.
- **Deterministic & NativeAOT-Native**: Every temporal/age rule uses injected `TimeProvider`; all validators, JSON converters, and DI registrations are closed-generic, trim-safe, and verified under full trimming (`TrimMode=full`).

---

## License

Beskar.Validation is free, source-available software licensed under the [MIT + No Capture License (MITNC-1.1)](https://github.com/Beskar-Libraries/Beskar.Validation/blob/main/LICENSE.md).

Disclaimer: Beskar.Validation is an independent, free, source-available software project and is not affiliated with, endorsed by, or sponsored by The Walt Disney Company or Lucasfilm Ltd.
