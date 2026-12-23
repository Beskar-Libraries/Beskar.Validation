# Validation Attributes Reference

Complete reference for all **92 attributes** in `Beskar.Validation.Contracts.Attributes`.

## Common Base: `ValidationRuleAttribute`

Every rule attribute listed below (except metadata/marker attributes) derives from `abstract class ValidationRuleAttribute : Attribute` and supports six optional named properties:

| Property | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Code` | `string?` | `null` | Overrides the default dotted `ValidationErrorCodes` constant emitted on failure. |
| `Message` | `string?` | `null` | Overrides the default English failure message. |
| `Severity` | `ValidationSeverity` | `ValidationSeverity.Error` | Finding severity (`Error`, `Warning`, or `Info`). Warnings block only when `ValidationOptions.TreatWarningsAsErrors` is `true`. |
| `RuleSet` | `string?` | `null` | Restricts execution to matching `ValidationOptions.RuleSet` (supports `"*"` and comma-separated rule set names). |
| `When` | `string?` | `null` | Name of an accessible `bool` property, field, or parameterless `bool` method on the type; rule runs only when it evaluates to `true` (`BV0006` if missing/inaccessible). |
| `Unless` | `string?` | `null` | Name of an accessible `bool` property, field, or parameterless `bool` method on the type; rule is skipped when it evaluates to `true` (`BV0006` if missing/inaccessible). |

> [!TIP]
> On C# positional `record` / `record struct` types, attributes placed directly on primary constructor parameters (`record Foo([Required, Email] string Email)`) are automatically merged onto the synthesized properties by the source generator.

---

## 1. Type, Assembly & Metadata Attributes (6)

These control code generation, naming, privacy redaction, and opt-out behavior (they inherit `Attribute`, not `ValidationRuleAttribute`).

| Attribute | Targets | Constructor & Options | Behavior |
| :--- | :--- | :--- | :--- |
| `[Validate]` (`ValidateAttribute`) | `Class \| Struct` | `DefaultFailureMode = ValidationFailureMode.CollectAll`, `AutoValidateNested = true`, `RegisterInDi = true`, `UseJsonPropertyNames = false` | Opts a `partial` class, struct, record, or record struct into compile-time `IStaticValidatable<T>` generation (`BV0001` if not partial, `BV0002` if static/ref struct). |
| `[ValidationModule]` (`ValidationModuleAttribute`) | `Assembly` | `(string moduleName)` | Sets the module suffix used by generated `Add<Module>Validators()` and `Add<Module>ValidationJsonConverters()` extensions (defaults to sanitized assembly name). |
| `[ValidationName]` (`ValidationNameAttribute`) | `Property \| Field \| Parameter` | `(string name)` | Overrides the field name used in error `PropertyPath` and default messages (takes precedence over `[JsonPropertyName]`). |
| `[Sensitive]` (`SensitiveAttribute`) | `Property \| Field \| Parameter` | *(none)* | Marks a member as sensitive so attempted values are always emitted as `"[REDACTED]"` when `ValidationOptions.IncludeAttemptedValues` is enabled (automatically implied by `[CreditCard]`). |
| `[SkipValidation]` (`SkipValidationAttribute`) | `Property \| Field \| Parameter` | *(none)* | Suppresses automatic nested object and collection validation (`AutoValidateNested`) for the decorated member. |
| `[AllowExplicitNull]` (`AllowExplicitNullAttribute`) | `Property \| Field \| Parameter` | *(none)* | Explicitly permits JSON `null` (`PatchState.Null`) on `Patch<T>` / `Optional<T>` members even when the inner type `T` is non-nullable. |

---

## 2. Presence & Tri-State PATCH Rules (6)

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[Required]` (`RequiredAttribute`) | `AllowWhitespace = false` | Any member (including `Patch<T>` / `Optional<T>`) | `validation.required` (`validation.id.empty` for `[TypeSafeId]`) | Rejects `null`, empty/whitespace strings (unless `AllowWhitespace = true`), empty collections, `Guid.Empty`, empty `[TypeSafeId]`, `default` temporals, and omitted/null `Patch<T>`/`Optional<T>`. |
| `[NotNull]` (`NotNullAttribute`) | *(none)* | Reference types, `Nullable<T>`, `Patch<T>`, `Optional<T>` | `validation.not_null` (`validation.patch.null_not_allowed` on wrappers) | Rejects `null` (or explicit `PatchState.Null` on wrappers while still allowing `Omitted`). |
| `[NotEmpty]` (`NotEmptyAttribute`) | `AllowWhitespace = false` | `string`, collections, `Guid`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeSpan`, `[TypeSafeId]` | `validation.not_empty` (`validation.id.empty` for `[TypeSafeId]`) | Rejects empty values when non-null (allows `null` and omitted wrappers). |
| `[NotDefault]` (`NotDefaultAttribute`) | *(none)* | Any type (commonly value types) | `validation.not_default` | Rejects `EqualityComparer<T>.Default.Equals(value, default!)` when non-null. |
| `[MustBeSpecified]` (`MustBeSpecifiedAttribute`) | *(none)* | `Patch<T>`, `Optional<T>` (`BV0003` on non-wrappers) | `validation.patch.omitted` | Rejects `PatchState.Omitted` while still allowing explicit `Null` (when permitted) or `Value`. |
| `[DisallowExplicitNull]` (`DisallowExplicitNullAttribute`) | *(none)* | `Patch<T>`, `Optional<T>`, nullable members | `validation.patch.null_not_allowed` (`validation.not_null` on direct members) | Explicitly forbids `PatchState.Null` even on `Patch<string?>` / `Optional<int?>` while still allowing `Omitted`. |

---

## 3. Length & Sizing Rules (4)

All four attributes allow multiple declarations (`AllowMultiple = true`) so you can combine e.g. `Utf16Chars` and `Utf8Bytes` limits on the same string. `Mode` is ignored on collections, where `.Length` / `.Count` / `CountFast` is measured in O(1).

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[Length]` (`LengthAttribute`) | `(int min, int max)`, `Mode = StringLengthMode.Utf16Chars` | `string`, arrays, lists, collections, dictionaries, `Memory<T>`, `ReadOnlyMemory<T>`, `IEnumerable<T>` | `validation.length` | Enforces `min <= length <= max` (`BV0004` if `min < 0` or `max < min`). Supports `Utf16Chars`, `Utf8Bytes`, and `UnicodeRunes`. |
| `[MinLength]` (`MinLengthAttribute`) | `(int length)`, `Mode = StringLengthMode.Utf16Chars` | `string`, all collection categories | `validation.min_length` | Enforces `length >= min` (`BV0004` if `< 0`). |
| `[MaxLength]` (`MaxLengthAttribute`) | `(int length)`, `Mode = StringLengthMode.Utf16Chars` | `string`, all collection categories | `validation.max_length` | Enforces `length <= max` (`BV0004` if `< 0`). |
| `[ExactLength]` (`ExactLengthAttribute`) | `(int length)`, `Mode = StringLengthMode.Utf16Chars` | `string`, all collection categories | `validation.exact_length` | Enforces `length == exact` (`BV0004` if `< 0`). |

---

## 4. Numeric, Sign, Precision & Step Rules (12)

Range/bound attributes accept `long`, `double`, or invariant `string` literals (enabling exact `decimal`, `DateOnly`, `TimeOnly`, `DateTime`, `DateTimeOffset`, and `TimeSpan` bounds). All numeric comparisons are negated (`!(value >= min)`) so IEEE-754 `NaN` fails closed. Compile-time target range overflow emits `BV0011`.

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[Range]` (`RangeAttribute`) | `(long min, long max)` / `(double min, double max)` / `(string min, string max)`; `ExclusiveMin = false`, `ExclusiveMax = false` | Numeric types, numeric `[TypeSafeId]`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan` | `validation.range` | Enforces lower and upper bounds (inclusive or exclusive). Allows multiple declarations; `BV0004` if `min > max`. |
| `[Min]` (`MinAttribute`) | `(long value)` / `(double value)` / `(string value)`; `Exclusive = false` | Same ordered comparable types as `[Range]` | `validation.min` | Enforces `value >= min` (or `>` when `Exclusive = true`). Allows multiple. |
| `[Max]` (`MaxAttribute`) | `(long value)` / `(double value)` / `(string value)`; `Exclusive = false` | Same ordered comparable types as `[Range]` | `validation.max` | Enforces `value <= max` (or `<` when `Exclusive = true`). Allows multiple. |
| `[GreaterThan]` (`GreaterThanAttribute`) | `(long value)` / `(double value)` / `(string value)` | Same ordered comparable types as `[Range]` | `validation.greater_than` | Enforces strict `value > threshold`. Allows multiple. |
| `[LessThan]` (`LessThanAttribute`) | `(long value)` / `(double value)` / `(string value)` | Same ordered comparable types as `[Range]` | `validation.less_than` | Enforces strict `value < threshold`. Allows multiple. |
| `[Positive]` (`PositiveAttribute`) | *(none)* | All numeric types + numeric `[TypeSafeId]` | `validation.positive` | Enforces `value > 0`. |
| `[NonNegative]` (`NonNegativeAttribute`) | *(none)* | All numeric types + numeric `[TypeSafeId]` | `validation.non_negative` | Enforces `value >= 0`. |
| `[Negative]` (`NegativeAttribute`) | *(none)* | Signed numeric types + signed `[TypeSafeId]` (`BV0003` on unsigned) | `validation.negative` | Enforces `value < 0`. |
| `[NonPositive]` (`NonPositiveAttribute`) | *(none)* | All numeric types + numeric `[TypeSafeId]` | `validation.non_positive` | Enforces `value <= 0`. |
| `[Finite]` (`FiniteAttribute`) | *(none)* | `float`, `double`, `Half` | `validation.finite` | Rejects `NaN`, `+Infinity`, and `-Infinity`. |
| `[PrecisionScale]` (`PrecisionScaleAttribute`) | `(int precision, int scale)`, `IgnoreTrailingZeros = false` | `decimal` | `validation.precision_scale` | Zero-allocation `decimal.GetBits` check ensuring total digits `<= precision` and fractional scale `<= scale` (`BV0004` if invalid). |
| `[MultipleOf]` (`MultipleOfAttribute`) | `(long step)` / `(double step)` / `(string step)` | All numeric types + numeric `[TypeSafeId]` | `validation.multiple_of` | Enforces exact step divisibility (with floating-point epsilon `1e-9` for floats). `BV0004` if `step <= 0`. Allows multiple. |

---

## 5. String Content, Character Class & Pattern Rules (14)

All string rules run in linear time on `ReadOnlySpan<char>` without intermediate allocations (`string` members only; `BV0003` on non-strings).

| Attribute | Constructor & Options | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- |
| `[Ascii]` (`AsciiAttribute`) | `PrintableOnly = false` | `validation.ascii` | Validates 7-bit ASCII (`Ascii.IsValid`), or printable ASCII `0x20`-`0x7E` when `PrintableOnly = true`. |
| `[Alpha]` (`AlphaAttribute`) | `AllowUnicode = false` | `validation.alpha` | Validates ASCII letters (`char.IsAsciiLetter`), or Unicode letters (`char.IsLetter`) when `AllowUnicode = true`. |
| `[AlphaNumeric]` (`AlphaNumericAttribute`) | `AllowUnicode = false` | `validation.alphanumeric` | Validates ASCII letters/digits, or Unicode letters/digits when `AllowUnicode = true`. |
| `[DigitsOnly]` (`DigitsOnlyAttribute`) | *(none)* | `validation.digits_only` | Validates ASCII decimal digits `0`-`9` only. |
| `[NoWhitespace]` (`NoWhitespaceAttribute`) | *(none)* | `validation.no_whitespace` | Rejects any character matching `char.IsWhiteSpace`. |
| `[NoControlChars]` (`NoControlCharsAttribute`) | `AllowTab = false`, `AllowNewLines = false` | `validation.no_control_chars` | Rejects Unicode control chars (`char.IsControl`) plus line/paragraph separators (`\u2028`/`\u2029`), optionally permitting `\t` or `\r`/`\n`. |
| `[Trimmed]` (`TrimmedAttribute`) | *(none)* | `validation.trimmed` | Rejects leading or trailing whitespace. |
| `[StartsWith]` (`StartsWithAttribute`) | `(string prefix)`, `Comparison = StringComparison.Ordinal` | `validation.starts_with` | Span-based prefix check. Allows multiple. |
| `[EndsWith]` (`EndsWithAttribute`) | `(string suffix)`, `Comparison = StringComparison.Ordinal` | `validation.ends_with` | Span-based suffix check. Allows multiple. |
| `[Contains]` (`ContainsAttribute`) | `(string value)`, `Comparison = StringComparison.Ordinal` | `validation.contains` | Span-based substring check. Allows multiple. |
| `[DoesNotContain]` (`DoesNotContainAttribute`) | `(string value)`, `Comparison = StringComparison.Ordinal` | `validation.does_not_contain` | Rejects strings containing `value`. Allows multiple. |
| `[Pattern]` (`PatternAttribute`) | `(string pattern)`, `Options = RegexOptions.CultureInvariant`, `TimeoutMilliseconds = 250` | `validation.pattern` (`validation.pattern.timeout` on timeout) | Emits a `static readonly Regex` field with compile-time pattern validation (`BV0009`), ReDoS timeout protection, and `RegexOptions.NonBacktracking` support. Allows multiple. |
| `[Slug]` (`SlugAttribute`) | `AllowUnderscore = false` | `validation.slug` | Validates lowercase URL-safe slugs (`a-z`, `0-9`, single `-`, optionally `_`, no leading/trailing/consecutive separators). |
| `[SemVer]` (`SemVerAttribute`) | *(none)* | `validation.semver` | Validates strict Semantic Versioning 2.0.0 (`MAJOR.MINOR.PATCH[-prerelease][+build]`). |

---

## 6. Network, Identity, Standards & Encoding Rules (13)

All format helpers are ReDoS-free and operate on `ReadOnlySpan<char>`.

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[Email]` (`EmailAttribute`) | `RequireTopLevelDomain = true` | `string` | `validation.email` | Linear-time RFC 5322 / RFC 1123 email check (local <= 64, total <= 254, no regex). |
| `[Url]` (`UrlAttribute`) | `(UriConstraintKind kind = UriConstraintKind.HttpOrHttps)`, `DisallowLocalhost = false`, `DisallowPrivateIp = false`, `DisallowUserInfo = true` | `string` | `validation.url` | Scheme validation (`HttpOrHttps`, `HttpsOnly`, `Absolute`, `Relative`, `RelativeOrAbsolute`) with SSRF defenses (rejects control chars, whitespace, `\`, `//`, `%` zone IDs, `@` userinfo, trailing-dot/IDN localhost, loopback, embedded IPv4-in-IPv6, RFC 6890 private/reserved ranges, and multicast). |
| `[IpAddress]` (`IpAddressAttribute`) | `(IpAddressFamily family = IpAddressFamily.Any)`, `DisallowLoopback = false`, `DisallowPrivate = false`, `DisallowMulticast = false` | `string` | `validation.ip_address` | Strict dotted-quad IPv4 (no octal/short forms) and IPv6 literal validation (no `%` zone IDs), with family and RFC 6890 range filtering. |
| `[Hostname]` (`HostnameAttribute`) | `RequireDot = false` | `string` | `validation.hostname` | RFC 1035 / RFC 1123 DNS hostname check (max 253 chars, labels 1-63 chars, no leading/trailing hyphens, optional TLD dot requirement). |
| `[PhoneNumber]` (`PhoneNumberAttribute`) | `RequireE164 = true` | `string` | `validation.phone_number` | Strict E.164 (`+` followed by 7-15 digits, first digit `1`-`9`), or formatted international numbers with balanced parentheses (max 32 chars, 7-15 digits) when `RequireE164 = false`. |
| `[IsoCountryCode]` (`IsoCountryCodeAttribute`) | `IgnoreCase = false` | `string` | `validation.iso_country_code` | Validates 2-letter ISO 3166-1 alpha-2 codes against an ICU-derived `FrozenSet<string>` via zero-allocation span lookup. |
| `[IsoCurrencyCode]` (`IsoCurrencyCodeAttribute`) | `IgnoreCase = false` | `string` | `validation.iso_currency_code` | Validates 3-letter ISO 4217 currency codes (including `XAU`, `XAG`, `XPT`, `XPD`, `XDR`) via `FrozenSet<string>` span lookup. |
| `[Bcp47Language]` (`Bcp47LanguageAttribute`) | *(none)* | `string` | `validation.bcp47_language` | Validates BCP-47 language tags (2-3 letter primary subtag plus optional 1-8 char alphanumeric subtags, length 2-35). |
| `[GuidFormat]` (`GuidFormatAttribute`) | `Version = 0`, `DisallowEmpty = true` | `string`, `Guid`, `Guid`-backed `[TypeSafeId]` | `validation.guid` | Validates strict GUID syntax (rejecting leading/trailing whitespace on strings), optional non-empty check, and optional UUID version `1`-`8` (`BV0004` if outside `0`-`8`). |
| `[Base64]` (`Base64Attribute`) | *(none)* | `string` | `validation.base64` | Validates canonical RFC 4648 Base64 (length multiple of 4, valid padding, zero trailing unused bits) without decoding allocations. |
| `[Base64Url]` (`Base64UrlAttribute`) | *(none)* | `string` | `validation.base64_url` | Validates canonical RFC 4648 URL-safe Base64 (`-`/`_`, optional valid `=` padding, zero trailing unused bits). |
| `[Hex]` (`HexAttribute`) | `RequireEvenLength = false`, `AllowPrefix = false` | `string` | `validation.hex` | Validates ASCII hexadecimal characters with optional `0x`/`0X` prefix and even-length enforcement. |
| `[JsonString]` (`JsonStringAttribute`) | `RequireObject = false`, `MaxDepth = 32` | `string` | `validation.json` | Validates strict JSON via `Utf8JsonReader` using stack/pooled UTF-8 buffers (disallows comments and trailing commas; `BV0004` if `MaxDepth <= 0`). |

---

## 7. Financial & Payment Rules (2)

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[CreditCard]` (`CreditCardAttribute`) | `(CreditCardNetwork network = CreditCardNetwork.Any)`, `AllowSeparators = true` | `string` | `validation.credit_card` | Zero-allocation Luhn checksum and network prefix check (`Any`, `Visa`, `Mastercard`, `Amex`, `Discover`, 13-19 digits, max 32 chars). Automatically implies `[Sensitive]` redaction. |
| `[Iban]` (`IbanAttribute`) | `AllowSpaces = true` | `string` | `validation.iban` | Validates ISO 13616 IBAN structure, check digits (`02`-`98`), country-specific lengths across 36 countries, and mod-97 checksum (`remainder == 1`). |

---

## 8. Value Sets, Parsing, Enums & `Beskar.Memory` Rules (5)

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[AllowedValues]` (`AllowedValuesAttribute`) | `(params object[] values)`, `IgnoreCase = false` | Primitives, `string`, `char`, `bool`, `decimal`, `Half`, enums | `validation.allowed_values` | Emits compile-time pattern matching (`val is ...`) or `OrdinalIgnoreCase` checks. `BV0004` if empty or type-incompatible. |
| `[DisallowedValues]` (`DisallowedValuesAttribute`) | `(params object[] values)`, `IgnoreCase = false` | Same as `[AllowedValues]` | `validation.disallowed_values` | Rejects any value matching the forbidden set. `BV0004` if empty or type-incompatible. |
| `[Parsable]` (`ParsableAttribute`) | `(Type targetType)` | `string` | `validation.parsable` | Verifies `targetType` is a closed accessible type implementing `ISpanParsable<T>` (or `[TypeSafeId]`) at compile time (`BV0008`), then calls `T.TryParse(span, CultureInfo.InvariantCulture, out _)` via constrained generic helper. Allows multiple. |
| `[DefinedEnum]` (`DefinedEnumAttribute`) | `DisallowZero = false` | Any `enum`, `[Flags]` enum, or `[FastEnum]` | `validation.enum.undefined` | Uses `.IsFastDefined()` for `[FastEnum]`, bitmask check for `[Flags]`, or compile-time switch pattern over enum members (zero reflection / zero boxing). Optionally rejects `0`. |
| `[ValidTypeSafeId]` (`ValidTypeSafeIdAttribute`) | `RequirePositive = false`, `GuidVersion = 0` | `[TypeSafeId]` / `ITypeSafeIdentifier<T>` | `validation.id.empty` | Rejects `Guid.Empty` (plus optional UUID version `1`-`8`), `0` (or `<= 0` when `RequirePositive = true`) on integer IDs, or `default` on other IDs (`BV0004` if `GuidVersion` outside `0`-`8`). |

---

## 9. Temporal & Age Rules (6)

Every temporal rule uses `ValidationContext.TimeProvider` (defaulting to `TimeProvider.System`, injectable for 100% deterministic tests) and clamps arithmetic against `DateTimeOffset.MinValue`/`MaxValue` overflow.

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[InPast]` (`InPastAttribute`) | `ToleranceSeconds = 0` | `DateTime`, `DateTimeOffset`, `DateOnly` | `validation.in_past` | Enforces `value < now + tolerance` (or `< todayUtc` for `DateOnly`). |
| `[InFuture]` (`InFutureAttribute`) | `ToleranceSeconds = 0` | `DateTime`, `DateTimeOffset`, `DateOnly` | `validation.in_future` | Enforces `value > now - tolerance` (or `> todayUtc` for `DateOnly`). |
| `[WithinPast]` (`WithinPastAttribute`) | `(long seconds)` | `DateTime`, `DateTimeOffset` | `validation.within_past` | Enforces `now - seconds <= value <= now` (`BV0004` if `seconds <= 0`). |
| `[WithinFuture]` (`WithinFutureAttribute`) | `(long seconds)` | `DateTime`, `DateTimeOffset` | `validation.within_future` | Enforces `now <= value <= now + seconds` (`BV0004` if `seconds <= 0`). |
| `[MinAge]` (`MinAgeAttribute`) | `(int years)` | `DateOnly`, `DateTime`, `DateTimeOffset` | `validation.min_age` | Enforces full calendar age `>= years` and `birthDate <= todayUtc` (`BV0004` if `years < 0`). |
| `[MaxAge]` (`MaxAgeAttribute`) | `(int years)` | `DateOnly`, `DateTime`, `DateTimeOffset` | `validation.max_age` | Enforces full calendar age `<= years` and `birthDate <= todayUtc` (`BV0004` if `years < 0`). |

---

## 10. Cross-Field Property Comparisons & Conditional Rules (9)

All cross-field attributes allow multiple declarations (`AllowMultiple = true`), validate target existence and type compatibility at compile time (`BV0005`), and seamlessly handle `Patch<T>` / `Optional<T>` and nullable targets.

| Attribute | Constructor & Options | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- |
| `[EqualToProperty]` (`EqualToPropertyAttribute`) | `(string otherProperty)`, `IgnoreCase = false` | `validation.equal_to` | Enforces equality with `otherProperty` (supports `OrdinalIgnoreCase` for strings; skips when a wrapped target is `Omitted`). |
| `[NotEqualToProperty]` (`NotEqualToPropertyAttribute`) | `(string otherProperty)`, `IgnoreCase = false` | `validation.not_equal_to` | Enforces inequality with `otherProperty`. |
| `[GreaterThanProperty]` (`GreaterThanPropertyAttribute`) | `(string otherProperty)` | `validation.greater_than_property` | Enforces strict `value > other` (fail-closed on `NaN`, numeric/temporal/ID comparable types). |
| `[GreaterThanOrEqualToProperty]` (`GreaterThanOrEqualToPropertyAttribute`) | `(string otherProperty)` | `validation.greater_than_or_equal_property` | Enforces `value >= other`. |
| `[LessThanProperty]` (`LessThanPropertyAttribute`) | `(string otherProperty)` | `validation.less_than_property` | Enforces strict `value < other`. |
| `[LessThanOrEqualToProperty]` (`LessThanOrEqualToPropertyAttribute`) | `(string otherProperty)` | `validation.less_than_or_equal_property` | Enforces `value <= other`. |
| `[RequiredIf]` (`RequiredIfAttribute`) | `(string otherProperty, object? expectedValue = null)`, `AllowWhitespace = false` | `validation.required` | Requires this member to be populated when `otherProperty == expectedValue` (for `bool` targets, omitted `expectedValue` defaults to `true`). |
| `[RequiredUnless]` (`RequiredUnlessAttribute`) | `(string otherProperty, object? expectedValue = null)`, `AllowWhitespace = false` | `validation.required` | Requires this member to be populated unless `otherProperty == expectedValue`. |
| `[ProhibitedIf]` (`ProhibitedIfAttribute`) | `(string otherProperty, object? expectedValue = null)` | `validation.prohibited` | Forbids this member from being populated when `otherProperty == expectedValue`. |

---

## 11. Cross-Field Group Rules (3)

Applied on the declaring `class` or `struct` (`AllowMultiple = true`). Requires at least 2 valid members (`BV0014`).

| Attribute | Constructor | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- |
| `[MutuallyExclusive]` (`MutuallyExclusiveAttribute`) | `(params string[] properties)` | `validation.mutually_exclusive` | Fails if more than 1 listed property is populated. |
| `[AtLeastOneRequired]` (`AtLeastOneRequiredAttribute`) | `(params string[] properties)` | `validation.at_least_one_required` | Fails if 0 listed properties are populated. |
| `[AllOrNone]` (`AllOrNoneAttribute`) | `(params string[] properties)` | `validation.all_or_none` | Fails if some, but not all, listed properties are populated. |

---

## 12. Nested Object, Collection & Per-Item Rules (10)

Collection rules work across arrays, `List<T>`, `IReadOnlyList<T>`, `IReadOnlyCollection<T>`, `IEnumerable<T>`, `Memory<T>`, `ReadOnlyMemory<T>`, and dictionaries (`Dictionary<K, V>` / `IDictionary<K, V>` / `IReadOnlyDictionary<K, V>`, validating values and pushing `[key]` segments).

| Attribute | Constructor & Options | Applicable Types | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[ValidateNested]` (`ValidateNestedAttribute`) | *(none)* | Nested `[Validate]` / `IBeskarValidatable` member | *(delegated)* | Explicitly triggers nested validation (also runs automatically when `AutoValidateNested = true`; emits `BV0012` warning if target is not validatable). |
| `[ValidateEach]` (`ValidateEachAttribute`) | `DisallowNullItems = false` | Any collection or dictionary | `validation.not_null` (for null items) + delegated | Validates every element (or dictionary value) with indexed `[i]` / `[key]` stack paths and depth tracking; optionally rejects `null` entries. |
| `[UniqueItems]` (`UniqueItemsAttribute`) | `KeyProperty = null`, `IgnoreCase = false` | Non-dictionary collections (`BV0003` on dictionaries) | `validation.unique_items` | Zero-allocation pairwise check for `<= 8` items and `HashSet<T>` for larger collections; supports projecting a key property (`BV0010` if missing) and case-insensitive string keys. |
| `[ItemNotNull]` (`ItemNotNullAttribute`) | *(none)* | Any collection or dictionary | `validation.not_null` | Rejects `null` elements / dictionary values at their exact `[i]` / `[key]` path. |
| `[ItemNotEmpty]` (`ItemNotEmptyAttribute`) | `AllowWhitespace = false` | Any collection or dictionary | `validation.not_empty` | Rejects empty/whitespace/default elements / dictionary values at their exact `[i]` / `[key]` path. |
| `[ItemLength]` (`ItemLengthAttribute`) | `(int min, int max)`, `Mode = StringLengthMode.Utf16Chars` | Collections / dictionaries of `string` | `validation.length` | Enforces string length bounds on every non-null element (`BV0004` if invalid bounds). Allows multiple. |
| `[ItemRange]` (`ItemRangeAttribute`) | `(long min, long max)` / `(double min, double max)` / `(string min, string max)` | Collections / dictionaries of ordered comparable elements | `validation.range` | Enforces inclusive bounds on every non-null element (supports `Nullable<T>` elements with exact target range checking via `BV0011`). Allows multiple. |
| `[ItemEmail]` (`ItemEmailAttribute`) | `RequireTopLevelDomain = true` | Collections / dictionaries of `string` | `validation.email` | Validates every non-null string element as an email address. |
| `[ItemDefinedEnum]` (`ItemDefinedEnumAttribute`) | `DisallowZero = false` | Collections / dictionaries of enum / `[FastEnum]` / `[Flags]` | `validation.enum.undefined` | Validates every non-null enum element without reflection. |
| `[ItemValidTypeSafeId]` (`ItemValidTypeSafeIdAttribute`) | `RequirePositive = false`, `GuidVersion = 0` | Collections / dictionaries of `[TypeSafeId]` | `validation.id.empty` | Validates every non-null `[TypeSafeId]` element (`BV0004` if `GuidVersion` outside `0`-`8`). |

---

## 13. Custom Rules (1)

| Attribute | Targets | Constructor | Default Error Code | Behavior |
| :--- | :--- | :--- | :--- | :--- |
| `[CustomRule]` (`CustomRuleAttribute`) | `Class \| Struct \| Property \| Field \| Parameter` (`AllowMultiple = true`) | `(string methodName)` | `validation.custom` | Invokes an accessible instance or `static` method on the declaring type (or base type) with signature `void M(ref ValidationContext)`, `bool M()`, or (on members) `bool M(TValue)` (`BV0007` if missing, inaccessible, or wrong signature). |

---

## Supporting Enums

| Enum | Values | Used By |
| :--- | :--- | :--- |
| `ValidationFailureMode` | `CollectAll` (0), `FailFast` (1), `FailFastPerMember` (2) | `[Validate]`, `ValidationOptions` |
| `ValidationSeverity` | `Error` (0), `Warning` (1), `Info` (2) | `ValidationRuleAttribute`, `ValidationError` |
| `StringLengthMode` | `Utf16Chars` (0), `Utf8Bytes` (1), `UnicodeRunes` (2) | `[Length]`, `[MinLength]`, `[MaxLength]`, `[ExactLength]`, `[ItemLength]` |
| `UriConstraintKind` | `HttpOrHttps` (0), `HttpsOnly` (1), `Absolute` (2), `Relative` (3), `RelativeOrAbsolute` (4) | `[Url]` |
| `IpAddressFamily` | `Any` (0), `IPv4` (1), `IPv6` (2) | `[IpAddress]` |
| `CreditCardNetwork` | `Any` (0), `Visa` (1), `Mastercard` (2), `Amex` (3), `Discover` (4) | `[CreditCard]` |
| `PatchState` | `Omitted` (0), `Null` (1), `Value` (2) | `Patch<T>`, `Optional<T>` |
