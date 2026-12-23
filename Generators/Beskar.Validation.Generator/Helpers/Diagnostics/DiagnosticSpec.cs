using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Helpers.Diagnostics;

internal readonly record struct DiagnosticSpec(
   string DiagnosticId,
   SequenceArray<string> Arguments,
   LocationSpec? Location = null,
   string? DeduplicationKey = null);
