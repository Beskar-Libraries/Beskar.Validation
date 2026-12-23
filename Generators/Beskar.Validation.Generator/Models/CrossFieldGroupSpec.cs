using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Models;

internal readonly record struct CrossFieldGroupSpec(
   CrossFieldGroupKindSpec Kind,
   SequenceArray<CrossFieldMemberRefSpec> Members,
   string? Code,
   string? Message,
   byte Severity,
   string? RuleSet,
   ConditionMemberSpec WhenCondition,
   ConditionMemberSpec UnlessCondition);
