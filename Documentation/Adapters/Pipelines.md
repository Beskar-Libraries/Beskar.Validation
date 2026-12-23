# Beskar.Pipelines Adapter (`Beskar.Validation.Pipelines`)

`Beskar.Validation.Pipelines` integrates compile-time `Beskar.Validation` directly into `Beskar.Pipelines` as conditional pre-handler stages with zero allocation on valid requests.

## Exported Stages

The package declares `[assembly: ExportPipelineStage(...)]` for two conditional stages that `Beskar.Pipelines.Generator` discovers automatically:

| Stage | Order | Compiled Into Handler When | Hot-Path Allocation (Valid) |
| :--- | :---: | :--- | :---: |
| `BeskarValidationStage<TRequest, TResponse>` | `315` | Request has `[Validate]` and `TResponse : IPipelineFailureFactory<TResponse>` | **0 B** |
| `BeskarAsyncValidationStage<TRequest, TResponse>` | `316` | Request implements `IAsyncCustomValidatable` and `TResponse : IPipelineFailureFactory<TResponse>` | **0 B** (skipped when not implemented) |

Both stages execute **after** `AuthorizationStage` (`300`) and `FeatureGateStage` (`310`), and **before** `ConcurrencyLimitStage` (`350`), `RateLimitStage` (`400`), `IdempotencyStage` (`450`), `AuditStage` (`480`), and the handler itself.

When validation fails:
1. `context.SuppressRetry = true` prevents inner retry stages from retrying invalid inputs.
2. Any registered `IValidationObserver` is notified inside a shielded `try/catch`.
3. When `StoreFailureInContext` is `true` (default), the immutable `ValidationFailure` is attached to `PipelineContext` under `PipelineValidationContextKeys.ValidationFailure` (retrievable via `context.TryGetValidationFailure(out var failure)`).
4. The pipeline short-circuits with `TResponse.FromError(PipelineError.Validation(code, message))`.

---

## Setup

```csharp
builder.Services
   .AddBeskarValidation()
   .AddGeneratedValidators();

builder.Services
   .AddBeskarPipelines()
   .UseBeskarValidation(options =>
   {
      options.MaxErrors = 32;
      options.StoreFailureInContext = true;
      options.FormatAllErrorsInMessage = true;
   })
   .AddGeneratedPipelineHandlers();
```

### Multi-Assembly Modular Monolith

Compose validators and pipeline handlers from every module assembly in the host:

```csharp
builder.Services
   .AddBeskarValidation()
   .AddCommerceSharedValidators()
   .AddCommerceOrdersValidators()
   .AddCommerceBillingValidators()
   .AddGeneratedValidators();

builder.Services
   .AddBeskarPipelines()
   .UseBeskarValidation()
   .AddCommerceOrdersPipelineHandlers()
   .AddCommerceBillingPipelineHandlers()
   .AddGeneratedPipelineHandlers();
```

See [Examples/MultiAssembly/Pipelines](../../Examples/MultiAssembly/Pipelines) for a complete 4-project runnable modular monolith.

---

## `PipelineValidationOptions`

| Option | Default | Description |
| :--- | :--- | :--- |
| `FailureMode` | `null` | Global override; when `null`, honors each model's `[Validate(DefaultFailureMode = ...)]`. |
| `MaxErrors` | `64` | Maximum findings recorded per request. |
| `MaxDepth` | `32` | Maximum nested object/collection depth. |
| `IncludeAttemptedValues` | `false` | Captures non-sensitive attempted values on errors. |
| `TreatWarningsAsErrors` | `false` | Treats `ValidationSeverity.Warning` findings as blocking errors. |
| `StoreFailureInContext` | `true` | Stores `ValidationFailure` in `PipelineContext` for downstream RFC 7807 / RFC 9457 rendering. |
| `RuleSet` | `null` | Optional active rule set applied to pipeline requests. |
| `FormatAllErrorsInMessage` | `true` | Formats all recorded findings into `PipelineError.Message` (when `false`, uses only `FirstError.Message`). |
