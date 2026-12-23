# Engine, DI, Multi-Assembly & Source Generator

## Core Contracts & Entry Points

Decorating any `partial` class, struct, record, or record struct with `[Validate]` causes `Beskar.Validation.Generator` to implement `IStaticValidatable<TSelf>` (which inherits `IBeskarValidatable`):

- `public static void Validate(in TSelf instance, ref ValidationContext context)` - zero-boxing static entry point.
- `public void Validate(ref ValidationContext context)` - instance dispatch (emitted `virtual` on unsealed classes and `override` when inheriting a `[Validate]` base class).

### Direct Validation (Zero DI Overhead)

`ValidationModelExtensions` (and `ValidationRunner`) expose five extension methods on every `IStaticValidatable<T>`:

```csharp
// 1. Pooled result (0 B on valid path; dispose to return error buffer)
using var pooled = cmd.Validate();

// 2. Boolean validity check (0 B on BOTH valid and invalid paths)
var ok = cmd.IsValid();

// 3. Try pattern returning an immutable snapshot on failure
if (!cmd.TryValidate(out var failure))
{
   Console.WriteLine(failure.FormatSummary());
}

// 4. Native Beskar.Memory Result<T, ValidationFailure>
var result = cmd.ValidateToResult();

// 5. Native Beskar.Memory VoidResult<ValidationFailure>
var voidResult = cmd.ValidateToVoidResult();
```

### Stack-Allocated `ValidationContext`

`ValidationContext` is a `ref struct` holding a `[InlineArray(16)] ValidationPathStack` inline on the call stack:
- Nested objects, collections, and dictionaries push segments (`PushProperty`, `PushIndex`, `PushKey`) directly onto the stack buffer with zero heap allocation (spilling only beyond 16 segments).
- Full dotted paths (e.g. `Items[2].Address.PostalCode`) are materialized only when a rule fails.
- Error buffers are lazily rented from `ValidationErrorPool.Shared` on the first recorded finding and validated against version tokens and pool ownership on return.

### `ValidationOptions` & Rule Sets

| Option | Default | Description |
| :--- | :--- | :--- |
| `FailureMode` | `CollectAll` | `CollectAll`, `FailFast` (stop on first blocking error), or `FailFastPerMember`. Honors `[Validate(DefaultFailureMode = ...)]` unless explicitly set. |
| `MaxErrors` | `64` | Maximum recorded findings before setting `IsTruncated = true` and stopping. |
| `MaxDepth` | `32` | Maximum nested object/collection depth before emitting `validation.max_depth`. |
| `RuleSet` | `null` | Active rule set (`null` runs untagged rules; `"*"` runs all; comma-separated `"Create,Admin"` matches any listed set). |
| `Language` | `null` (`"en"` effective) | BCP-47 tag forwarded to `IValidationLocalizer`. |
| `TimeProvider` | `null` (`TimeProvider.System`) | Deterministic clock used by temporal and age rules. |
| `IncludeAttemptedValues` | `false` | Captures formatted attempted values (always redacted to `"[REDACTED]"` on `[Sensitive]` / `[CreditCard]`). |
| `TreatWarningsAsErrors` | `false` | Promotes `ValidationSeverity.Warning` findings to blocking errors. |

---

## Custom & Asynchronous Validation

1. **Method-level `[CustomRule("MethodName")]`**: Calls an accessible instance or `static` method with signature `void M(ref ValidationContext)`, `bool M()`, or (on members) `bool M(TValue)`.
2. **Synchronous `ICustomValidatable`**: Implement `void ValidateCustom(ref ValidationContext context)`; invoked automatically after generated rules unless `context.ShouldStop` is true.
3. **Asynchronous `IAsyncCustomValidatable`**: Implement `ValueTask ValidateCustomAsync(AsyncValidationContext context, CancellationToken ct)`. Executed by `IAsyncValidator<T>` (`CompositeAsyncValidator<T>`), `BeskarAsyncValidationStage` (`Beskar.Validation.Pipelines`), `BeskarValidationEndpointFilter<T>`, and `HttpContext.TryReadAndValidateJsonAsync<T>()`.

`AsyncValidationContext` exposes `Services` (`IServiceProvider?`), `TimeProvider`, `Options`, `Language`, `RuleSet`, `HasErrors`, `ErrorCount`, `IsTruncated`, `ShouldStop`, `MatchesRuleSet(...)`, and `AddError(...)`.

---

## Dependency Injection & `IOptions<T>` Validation

```csharp
builder.Services
   .AddBeskarValidation(new ValidationOptions { MaxErrors = 32 })
   .UseLocalizer<MyValidationLocalizer>()
   .UseObserver<MyValidationObserver>()
   .AddGeneratedValidators();

// Zero-reflection IOptions<T> validation (replaces ValidateDataAnnotations)
builder.Services.AddOptions<ServiceSettings>()
   .BindConfiguration("Service")
   .ValidateBeskar()
   .ValidateOnStart();
```

- `AddValidator<T>()` registers singleton `IValidator<T>` (`StaticValidator<T>`) and scoped `IAsyncValidator<T>` (`CompositeAsyncValidator<T>`) as closed generics (100% NativeAOT-safe).
- `IValidationObserver.OnValidationFailed(modelName, errors, isTruncated)` is always invoked inside a shielded `try/catch` so telemetry failures never turn validation errors into unhandled exceptions.
- `ValidateBeskar(ValidationOptions? options = null)` inherits DI-registered `ValidationOptions` and `TimeProvider`, and reports only blocking findings on failure.

---

## Multi-Assembly & `InternalsVisibleTo` Composition

Each assembly containing `[Validate]` types generates two extension classes:
1. **`public static class <Assembly>ValidationModuleExtensions`** (in `Beskar.Validation.Generated`) exposing `Add<Module>Validators()` and `Add<Module>ValidationJsonConverters()` for public types. Override `<Module>` via `[assembly: ValidationModule("Orders")]`.
2. **`internal static class <Assembly>GeneratedValidationExtensions`** exposing `AddGeneratedValidators()` and `AddGeneratedValidationJsonConverters()` (annotated with `[OverloadResolutionPriority(dependencyDepth)]`, and placed in `Beskar.Validation.Generated.<Module>` whenever the assembly declares `[InternalsVisibleTo]`).

In a modular monolith host:

```csharp
services
   .AddBeskarValidation()
   .AddSharedDomainValidators()
   .AddCatalogModuleValidators()
   .AddGeneratedValidators();
```

Cross-assembly `[Validate]` base-class inheritance (`Derived : SharedBase`) and cross-assembly nested objects work automatically without manual wiring.

---

## Roslyn Source Generator Diagnostics (`BV0001`-`BV0014`)

| ID | Severity | Cause |
| :--- | :--- | :--- |
| `BV0001` | Error | `[Validate]` type (or an enclosing type) is not declared `partial`. |
| `BV0002` | Error | `[Validate]` applied to a `static` class, `ref struct`, interface, or enum. |
| `BV0003` | Error | Validation attribute is not applicable to the member's type (e.g. `[Email]` on `int`, `[Negative]` on `uint`, `[MustBeSpecified]` on non-wrapper). |
| `BV0004` | Error | Invalid rule configuration (e.g. `Min > Max`, `Length < 0`, `MultipleOf <= 0`, `GuidVersion` outside `0`-`8`, incompatible `[AllowedValues]` constant). |
| `BV0005` | Error | Cross-field target property not found, inaccessible, or type-incompatible. |
| `BV0006` | Error | `When` or `Unless` condition member not found, inaccessible, or not a `bool` property/field/parameterless method. |
| `BV0007` | Error | `[CustomRule]` method not found, inaccessible, or has an unsupported signature. |
| `BV0008` | Error | `[Parsable(typeof(T))]` target is open-generic, unresolved, inaccessible (`file`/`private`), or does not implement `ISpanParsable<T>` / `[TypeSafeId]`. |
| `BV0009` | Error | `[Pattern]` regex syntax is invalid, empty, has `TimeoutMilliseconds <= 0`, or combines `RegexOptions.NonBacktracking` with `Compiled`/`RightToLeft`/`ECMAScript`. |
| `BV0010` | Error | `[UniqueItems(KeyProperty = ...)]` property was not found on the element type. |
| `BV0011` | Error | Numeric or temporal bound literal cannot be parsed in invariant culture or overflows the target type (e.g. `[Max(999)]` on `byte` or `List<byte?>`). |
| `BV0012` | Warning | `[ValidateNested]` or `[ValidateEach]` applied to a type that neither has `[Validate]` nor implements `IBeskarValidatable`. |
| `BV0013` | Error | Validated type or an enclosing container is `file`-local or an unresolved error type. |
| `BV0014` | Error | `[MutuallyExclusive]`, `[AtLeastOneRequired]`, or `[AllOrNone]` specifies fewer than 2 valid properties. |
