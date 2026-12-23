# Patch&lt;T&gt;, Optional&lt;T&gt;, Localization & RFC 7807 / RFC 9457

## Tri-State `Patch<T>` and `Optional<T>`

Standard C# DTOs cannot distinguish between an omitted JSON field (`{}`) and an explicit JSON `null` (`{"backupEmail": null}`). `Patch<T>` and `Optional<T>` are `readonly struct` wrappers carrying an explicit `PatchState`:

| State | Meaning | Validation Behavior |
| :--- | :--- | :--- |
| `PatchState.Omitted` | Property was absent from the payload | Skips value rules; fails only if `[Required]`, `[MustBeSpecified]`, or a triggered `[RequiredIf]`/`[RequiredUnless]` applies. |
| `PatchState.Null` | Property was explicitly set to JSON `null` | Allowed on nullable inner types (`Patch<string?>`, `Patch<int?>`) or with `[AllowExplicitNull]`; rejected with `validation.patch.null_not_allowed` on non-nullable inner types (`Patch<string>`, `Patch<int>`) or with `[DisallowExplicitNull]` / `[NotNull]`. |
| `PatchState.Value` | Concrete value was supplied | Unwraps `.Value` and runs all inner validation rules. |

Both structs support implicit conversion from `T`, `.Of(value)`, `.Null()`, `.Omitted()`, `.TryGetValue(out value)`, `.GetValueOrDefault(fallback)`, and `.Match(onValue, onNull, onOmitted)`.

### NativeAOT JSON Converters

For every assembly containing `Patch<T>` or `Optional<T>` members on `[Validate]` types, `Beskar.Validation.Generator` emits closed-generic converter registrations (including `TypeSafeIdJsonConverter<TId, TUnderlying>` when wrapping `[TypeSafeId]`):

```csharp
var jsonOptions = new JsonSerializerOptions
{
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

jsonOptions.AddGeneratedValidationJsonConverters();
// Or across assemblies:
// jsonOptions.AddCatalogModuleValidationJsonConverters().AddGeneratedValidationJsonConverters();
```

Use `PatchJsonConverter<T>` / `OptionalJsonConverter<T>` with your `[JsonSerializable]` `JsonSerializerContext` for zero-reflection NativeAOT deserialization.

---

## Streaming RFC 7807 / RFC 9457 Problem Details

`PooledValidationResult` and `ValidationFailure` write RFC 7807 / RFC 9457 JSON directly into any `IBufferWriter<byte>` or `Utf8JsonWriter` using pooled `Utf8JsonWriter` instances (`ValidationJsonWriterPool`):

```csharp
using var result = command.Validate();

if (result.IsInvalid)
{
   result.WriteProblemDetailsJson(bufferWriter, new ValidationProblemOptions
   {
      Status = 422,
      Instance = "/api/accounts",
      TraceId = traceId,
      IncludeViolations = true
   });
}
```

Emitted JSON includes both standard ASP.NET Core grouped `errors` (`Dictionary<string, string[]>`) and the RFC 9457 structured `violations` array (`field`, `code`, `message`, `severity`, optional `attemptedValue` when captured), plus `"truncated": true` when `MaxErrors` was reached:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 422,
  "instance": "/api/accounts",
  "errors": {
    "Email": ["Email must be a valid email address."]
  },
  "violations": [
    {
      "field": "Email",
      "code": "validation.email",
      "message": "Email must be a valid email address.",
      "severity": "Error"
    }
  ]
}
```

### `ValidationProblemOptions`

| Option | Default | Description |
| :--- | :--- | :--- |
| `Type` | `"https://tools.ietf.org/html/rfc9110#section-15.5.1"` | RFC 7807 `type` URI. |
| `Title` | `"One or more validation errors occurred."` | RFC 7807 `title`. |
| `Status` | `400` | HTTP status code. |
| `Detail` | `null` | Optional human-readable `detail`. |
| `Instance` | `null` | Optional request path `instance`. |
| `TraceId` | `null` | Optional `traceId` extension field. |
| `IncludeViolations` | `true` | Includes the structured `violations` array (defaults to `true` even for `default(ValidationProblemOptions)`). |
| `IncludeWarnings` | `false` | Includes `Warning` findings (automatically promoted to `true` when `TreatWarningsAsErrors` triggered the failure). |
| `IncludeNonErrors` | `false` | Includes both `Warning` and `Info` findings alongside errors. |

When you need a materialized object instead of streaming UTF-8 bytes, call `result.ToProblemDetails(...)` or `failure.ToProblemDetails(...)` (AOT-serializable via `ValidationProblemDetailsJsonContext.Default`).

---

## Localization & `ValidationErrorCodes`

Implement `IValidationLocalizer` or configure the built-in thread-safe `DictionaryValidationLocalizer`:

```csharp
var localizer = new DictionaryValidationLocalizer(
   new Dictionary<string, IReadOnlyDictionary<string, string>>
   {
      ["de"] = new Dictionary<string, string>
      {
         [ValidationErrorCodes.Email] = "{Property} muss eine gueltige E-Mail-Adresse sein.",
         [ValidationErrorCodes.Length] = "{Property} muss zwischen {Min} und {Max} Zeichen lang sein."
      }
   },
   fallbackLanguage: "en");
```

- **Tag Fallback**: Requests for `"de-AT"` automatically check `"de-AT"`, then `"de"`, then `fallbackLanguage`, then the rule's `defaultMessage` using zero-allocation `FrozenDictionary.GetAlternateLookup<ReadOnlySpan<char>>()`.
- **Template Placeholders**: `{Property}` (leaf property name), `{Path}` (full nested path such as `Address.Street`), `{Min}`, `{Max}`, `{Target}` (cross-field target name), and `{Extra}` (e.g. `[MultipleOf]` step).
- **Error Codes**: All built-in dotted codes are exposed as constants on `ValidationErrorCodes`.
