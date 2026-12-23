# C# Code Style & Architecture Guidelines

This document defines the mandatory coding style, performance, security, and architecture guidelines for the `Beskar.Validation` repository.

## File & Type Organization
* **Strictly One Type Per File**: Never declare more than one top-level type (`class`, `struct`, `record`, `record struct`, `interface`, `enum`, or `delegate`) in a single `.cs` file. Small spec models, records, attributes, exceptions, and enums must each reside in their own dedicated file.
* **File Naming**: Every `.cs` file must match the name of its declared type. Partial types split by responsibility must use `<TypeName>.<Responsibility>.cs`.
* **File-Scoped Namespaces & Clean `using` Directives**: Always use file-scoped namespaces (for example, `namespace Beskar.Validation.Engine;`). Never inline long namespace prefixes on type names; import namespaces with `using` directives instead.

## Indentation & Spacing
* **3-Space Indentation**: Always use exactly **3 spaces** for indentation across C# files and generated source output. Never use tabs or 4 spaces.
* **Line Endings**: Use LF (`\n`), UTF-8 without BOM, no trailing whitespace, and a final trailing newline (as enforced by `.editorconfig`).
* **Clean Vertical Spacing & Logical Blocks (No Code Blobs)**: Separate distinct conceptual sections with a single blank line (guards/validation, setup, processing phases, control-flow blocks, cleanup, and returns). Never use consecutive blank lines or leading/trailing blank lines directly inside `{` or `}`.

## Code Clarity & C# Language Features
* **Precise & Self-Explaining**: Type, method, and variable names should clearly state their intent.
* **Sharp XML Comments**: Document public APIs with concise XML summaries. Write single-line `<summary>` comments on one line for members; keep multi-line `<summary>` blocks for top-level types.
* **Implicit Typing (`var`)**: Prefer `var` for local variable declarations whenever the type is clear.
* **Explicit `public` in Interfaces**: Always write an explicit `public` access modifier on every interface member (methods, properties, indexers, events, and `static abstract` members).
* **Extension Blocks (`extension(...)`)**: Always declare extension methods and properties using C# 14 `extension(...)` blocks rather than legacy `this T` extension parameters.
* **Explicit Culture / `IFormatProvider`**: Always pass `CultureInfo.InvariantCulture` (or an explicit `IFormatProvider`) to `Parse`, `TryParse`, `ToString`, and `TryFormat` whenever an overload accepts one.
* **Collection Expressions**: Prefer C# collection expressions (`[1, 2, 3]`, `[]`) over array creation expressions (`new T[] { ... }`, `new[] { ... }`, `Array.Empty<T>()`).
* **Explicit `// ignored` in Empty `catch` Blocks**: Never leave an intentionally empty `catch` block blank in non-test code; always place `// ignored` inside the block.
* **Security First**: Fail closed on IEEE-754 `NaN`, SSRF/IP/open-redirect URLs, ReDoS timeouts, null request bodies, malformed JSON details, and sensitive attempted-value redaction.

## Performance & Span-First Design
* **Prefer Span-Based Operations**: Default to `Span<T>`, `ReadOnlySpan<T>`, `Memory<T>`, `ReadOnlyMemory<T>`, and `IBufferWriter<T>` for parsing, formatting, path materialization, and RFC 7807 JSON streaming instead of allocating intermediate strings or arrays.
* **Stack & Pooled Memory**: Use `stackalloc` for small bounded scratch buffers and pooled/rented owners (`SpanOwner<T>`, `BufferWriter<T>`, `ObjectPool<T>`) for larger buffers, always returning deterministically with versioned double-dispose protection.
* **Zero Reflection & NativeAOT Ready**: Keep library and hot paths reflection-free, trim-safe, and allocation-conscious. Avoid LINQ, boxing, and closure captures in hot paths.

## Beskar Ecosystem Usage
* **Use `Beskar.Memory` for Low-Level Primitives**: Prefer `Beskar.Memory` (`ObjectPool<T>`, `BufferWriter<T>`, `SpanOwner<T>`, `Result<TSuccess, TError>`, `VoidResult<TError>`, `SequenceArray<T>`) and native `[FastEnum]` / `[TypeSafeId]` support.
* **Isolate Internal-Only Source Generators from NuGet Consumers**: Always reference internal-only generator packages (such as `Beskar.Memory.Code.EnumGenerator`) with `PrivateAssets="analyzers;build;buildTransitive"`.
* **Optional First-Party Adapters**: Keep `Beskar.Validation.Pipelines` and `Beskar.Validation.AspNetCore` decoupled under `Adapters/` with `PrivateAssets="none"` on Core so the bundled source generator flows transitively.

## Custom Roslyn Source Generators
* **Target `netstandard2.0` with `PolySharp`**: Roslyn incremental generators target `netstandard2.0` (`<LangVersion>preview</LangVersion>`, `<EnforceExtendedAnalyzerRules>true</EnforceExtendedAnalyzerRules>`, `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`) with `PolySharp` (`PrivateAssets="all"`).
* **Strict Incremental Cacheability**: Never store Roslyn `ISymbol`, `SyntaxNode`, `SemanticModel`, `Location`, `Compilation`, or reference-compared collections in pipeline specs; always project into immutable, value-equatable specs.
* **Clean Splitting**: Organize into `ValidationGenerator.cs`, `.Attributes.cs`, `.Transform.cs`, `.Transform.Type.cs`, `.Transform.Rules.cs`, `.Diagnostics.cs`, `.Render.cs`, `Models/`, and `Rendering/`.

## Testing Guidelines
* **Framework**: Use `TUnit` on `Microsoft.Testing.Platform`.
* **Deterministic Tests**: Keep all tests 100% deterministic via injected `TimeProvider`, fixed seeds, and isolated state; never use sleeps.
* **No Underscores in Test Names**: Test method names must use PascalCase with no underscores (`_`).
* **Zero Comments in Tests**: Test files must not contain any inline, block, or XML comments.
