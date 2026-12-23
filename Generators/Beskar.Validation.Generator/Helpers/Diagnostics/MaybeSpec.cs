using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Helpers.Diagnostics;

internal readonly record struct MaybeSpec<T>(
   bool HasValue,
   T Value,
   SequenceArray<DiagnosticSpec> Diagnostics);
