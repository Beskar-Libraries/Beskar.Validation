# ASP.NET Core Adapter (`Beskar.Validation.AspNetCore`)

`Beskar.Validation.AspNetCore` provides NativeAOT-safe Minimal API endpoint filters, JSON binding helpers, `IResult` factories, and pooled RFC 7807 / RFC 9457 `PipeWriter` streaming.

## Configuration

```csharp
builder.Services.ConfigureHttpJsonOptions(o =>
{
   o.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default);
   o.SerializerOptions.AddGeneratedValidationJsonConverters();
});

builder.Services.AddBeskarAspNetValidation(options =>
{
   options.DefaultStatusCode = StatusCodes.Status422UnprocessableEntity;
   options.IncludeViolations = true;
   options.NegotiateAcceptLanguage = true;
});
```

---

## Minimal API Endpoint & Route-Group Filters

Attach `.WithBeskarValidation<TRequest>()` to any `RouteHandlerBuilder` or `RouteGroupBuilder`:

```csharp
app.MapPost("/api/products", (CreateProductRequest req) =>
      Results.Created($"/api/products/{req.Sku}", req))
   .WithBeskarValidation<CreateProductRequest>();

var adminGroup = app.MapGroup("/api/admin")
   .WithBeskarValidation<AdminActionRequest>();
```

`BeskarValidationEndpointFilter<TRequest>` executes:
1. Null body protection (`RejectNullBody = true` by default -> `400` / configured status with `validation.null_instance`).
2. `Accept-Language` negotiation (RFC 9110 `q=` quality-weighted, zero intermediate allocations, bounded to 16 entries) and DI `TimeProvider` resolution.
3. Synchronous `IStaticValidatable<TRequest>` validation + shielded `IValidationObserver` notification.
4. Asynchronous `IAsyncCustomValidatable.ValidateCustomAsync(...)` when implemented.
5. Streams `application/problem+json; charset=utf-8` directly into `HttpResponse.BodyWriter` via a pooled `PooledProblemBufferWriter` (never disposing a `Utf8JsonWriter` directly over an aborted pipe).

---

## Tri-State PATCH Binding & Streaming Helpers

```csharp
app.MapPatch("/api/products/{sku}", async (string sku, HttpContext http) =>
{
   var (isValid, patch) = await http.TryReadAndValidateJsonAsync(patchTypeInfo, ct: http.RequestAborted);

   if (!isValid || patch is null)
   {
      return Results.Empty; // RFC 7807 / RFC 9457 response already written
   }

   return Results.Ok(new { sku, name = patch.Name.State, price = patch.Price.State });
});
```

Additional `HttpContext` and `IResult` helpers:
- `http.WriteValidationProblemAsync(in pooledResult, options, ct)` - streams RFC 7807 / RFC 9457 JSON directly from a `PooledValidationResult`.
- `http.WriteValidationProblemAsync(failure, options, ct)` - streams from an immutable `ValidationFailure`.
- `ValidationResults.Problem(in pooledResult, options)` / `ValidationResults.Problem(failure, options)` - returns `ValidationProblemResult` implementing `IResult`, `IStatusCodeHttpResult`, and `IContentTypeHttpResult`.

---

## `AspNetValidationOptions`

| Option | Default | Description |
| :--- | :--- | :--- |
| `DefaultStatusCode` | `400` | HTTP status code for validation failures (commonly `400` or `422`). |
| `TypeUri` | `ValidationProblemOptions.DefaultType` | RFC 7807 `type` URI. |
| `Title` | `ValidationProblemOptions.DefaultTitle` | RFC 7807 `title`. |
| `IncludeViolations` | `true` | Emits the RFC 9457 `violations` array alongside grouped `errors`. |
| `IncludeTraceId` | `true` | Populates `traceId` from response `X-Correlation-Id` (when non-whitespace) or `HttpContext.TraceIdentifier`. |
| `IncludeInstance` | `true` | Populates `instance` from `HttpRequest.Path`. |
| `IncludeNonErrors` | `false` | Includes `Warning` and `Info` entries alongside blocking errors. |
| `ExposeJsonExceptionDetails` | `false` | When `false` (default), hides raw `JsonException.Message` to prevent internal schema leakage. |
| `RejectNullBody` | `true` | Rejects `null` reference-type body arguments fail-closed in endpoint filters. |
| `NegotiateAcceptLanguage` | `true` | Extracts highest-quality valid BCP-47 tag from `Accept-Language` when `ValidationOptions.Language` is unset. |
| `ValidationOptions` | `ValidationOptions.Default` | Default engine options applied to HTTP validations. |
