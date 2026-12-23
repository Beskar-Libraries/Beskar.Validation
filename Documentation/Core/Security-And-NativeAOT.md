# Security Hardening & NativeAOT

## ReDoS Protection

- **Linear-time built-ins**: `[Email]`, `[Hostname]`, `[PhoneNumber]`, `[Slug]`, `[SemVer]`, `[Base64]`, `[Base64Url]`, `[Hex]`, `[Iban]`, `[CreditCard]`, `[IsoCountryCode]`, `[IsoCurrencyCode]`, and `[Bcp47Language]` do **not** use regular expressions; every check executes in strict linear time on `ReadOnlySpan<char>`.
- **Bounded `[Pattern]` execution**: Every `[Pattern]` generates a `static readonly Regex` with a mandatory match timeout (default `250 ms`). Match timeouts are caught by `ValidationRegexHelpers.SafeIsMatch` and converted fail-closed into `validation.pattern.timeout` (never unhandled exceptions).
- **`RegexOptions.NonBacktracking`**: Supported directly (`[Pattern("...", Options = RegexOptions.NonBacktracking)]`) and verified at compile time to reject incompatible flag combinations (`Compiled`, `RightToLeft`, `ECMAScript`) via `BV0009`.

## SSRF, Open Redirect & Injection Hardening

- **`[Url]`**:
  - Rejects control characters, whitespace, backslashes (`\`), protocol-relative open redirects (`//evil.example`), and `%` IPv6 zone IDs.
  - `DisallowUserInfo` defaults to `true`, blocking credential/authority confusion (`https://trusted.com@evil.com`).
  - `DisallowLocalhost` normalizes IDN hosts and strips trailing dots before blocking `localhost`, `*.localhost`, `localhost.localdomain`, `ip6-localhost`, `ip6-loopback`, IPv4 `127.0.0.0/8`, IPv6 `::1`, and IPv4-embedded IPv6 loopback encodings (`::ffff:127.0.0.1`, `::127.0.0.1`, `64:ff9b::127.0.0.1`, `2002:7f00::1`).
  - `DisallowPrivateIp` blocks all RFC 6890 non-global IPv4/IPv6 ranges (`0.0.0.0/8`, `10.0.0.0/8`, `100.64.0.0/10`, `127.0.0.0/8`, `169.254.0.0/16` cloud metadata, `172.16.0.0/12`, `192.0.0.0/24`, `192.0.2.0/24`, `192.168.0.0/16`, `198.18.0.0/15`, `198.51.100.0/24`, `203.0.113.0/24`, `240.0.0.0/4`, `255.255.255.255`, multicast, IPv6 ULA `fc00::/7`, link-local, site-local, Teredo, 6to4, NAT64, documentation, and discard prefixes).
- **`[IpAddress]`**: Rejects legacy octal/hex/short IPv4 forms (`0177.0.0.1`, `2130706433`) via strict dotted-quad validation and rejects `%` zone IDs.
- **`[NoControlChars]`**: Rejects ASCII/Unicode control characters plus Unicode line/paragraph separators (`\u2028`, `\u2029`) to prevent log and header injection.
- **`[Base64]` / `[Base64Url]`**: Enforces canonical zero trailing padding bits to prevent malleable encodings.

## Fail-Closed Numerics, Privacy & Resource Budgets

- **IEEE-754 `NaN` fail-closed**: All generated range, sign, and cross-field ordering checks are emitted as negated valid predicates (`!(val >= min && val <= max)`), ensuring `double.NaN`, `float.NaN`, and `Half.NaN` always fail validation.
- **Sensitive Value Redaction**: `IncludeAttemptedValues` defaults to `false`. Even when enabled, any `[Sensitive]` or `[CreditCard]` member is always emitted as `"[REDACTED]"`.
- **DoS Budgets**: `ValidationOptions.MaxErrors` (default `64`) and `MaxDepth` (default `32`) cap error amplification and deeply nested payloads, plus `JsonStringAttribute.MaxDepth` (default `32`) caps nested JSON payloads.
- **Deterministic Time**: Every temporal and age rule reads from `ValidationContext.TimeProvider` and clamps `AddSeconds` against `DateTimeOffset` overflow.

## NativeAOT & Full Trimming

All four packages (`Beskar.Validation.Contracts`, `Beskar.Validation`, `Beskar.Validation.Pipelines`, `Beskar.Validation.AspNetCore`) ship with `<IsAotCompatible>true</IsAotCompatible>` and are verified under `PublishTrimmed=true`, `TrimMode=full`, `EnableAotAnalyzer=true`, and `EnableTrimAnalyzer=true` with zero warnings:

- Zero runtime reflection (`Type.GetProperties`, `Expression.Compile`, `MakeGenericType` over structs).
- All DI registrations (`AddGeneratedValidators()`, `Add<Module>Validators()`, `UseLocalizer<T>()`, `UseObserver<T>()`) are closed-generic and trim-annotated.
- Provide a source-generated `[JsonSerializable]` `JsonSerializerContext` alongside `AddGeneratedValidationJsonConverters()` when deserializing `Patch<T>` / `Optional<T>` under NativeAOT.
