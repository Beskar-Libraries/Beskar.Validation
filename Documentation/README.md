# Beskar.Validation Documentation

Reference guides for `Beskar.Validation` (`.NET 11`, NativeAOT-ready).

## Core
* [Validation Attributes Reference](Core/Validation-Attributes-Reference.md) - complete catalog of all 92 attributes, constructors, options, default values, applicable types, and emitted error codes.
* [Engine, DI, Multi-Assembly & Source Generator](Core/Engine-And-Source-Generator.md) - `IStaticValidatable<T>`, `ValidationRunner`, `ValidationContext`, `PooledValidationResult`, `ValidationFailure`, `Result<T, E>`, `ICustomValidatable` / `IAsyncCustomValidatable`, rule sets, `IOptions<T>.ValidateBeskar()`, multi-assembly & `InternalsVisibleTo` composition, and diagnostics `BV0001`-`BV0014`.
* [Patch&lt;T&gt;, Optional&lt;T&gt;, Localization & RFC 7807 / RFC 9457](Core/Patch-Optional-And-Rfc7807.md) - tri-state PATCH semantics, NativeAOT JSON converters, pooled RFC 7807 / RFC 9457 streaming JSON, `ValidationProblemOptions`, `DictionaryValidationLocalizer`, and canonical `ValidationErrorCodes`.
* [Security Hardening & NativeAOT](Core/Security-And-NativeAOT.md) - ReDoS timeouts and `NonBacktracking`, SSRF URL/IP defenses, `NaN` fail-closed comparisons, `[Sensitive]` redaction, `MaxErrors` / `MaxDepth` budgets, `TimeProvider` determinism, and full-trimming guidance.

## Adapters
* [Beskar.Pipelines (`Beskar.Validation.Pipelines`)](Adapters/Pipelines.md) - compile-time conditional sync (`315`) and async (`316`) pre-handler validation stages, `UseBeskarValidation(...)`, `PipelineValidationOptions`, `PipelineContext.TryGetValidationFailure(...)`, and multi-assembly modular monolith composition.
* [ASP.NET Core (`Beskar.Validation.AspNetCore`)](Adapters/AspNetCore.md) - `.WithBeskarValidation<T>()` endpoint & route-group filters, `HttpContext.TryReadAndValidateJsonAsync<T>()`, pooled `PipeWriter` RFC 7807 / RFC 9457 streaming, `ValidationResults.Problem(...)`, `ValidationProblemResult`, and RFC 9110 `Accept-Language` negotiation.
* [Beskar.Localization (`Beskar.Validation.Localization`)](Adapters/Localization.md) - compiled JSON/PO catalog validation messages via `CatalogValidationLocalizer`, CLDR TR35 plurals, localized field display names, ambient `ILocalizationContextAccessor` locale & per-tenant `ScopeId` overrides, and `UseBeskarLocalization(...)`.
