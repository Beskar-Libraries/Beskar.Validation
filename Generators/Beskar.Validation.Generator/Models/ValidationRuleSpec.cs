using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Models;

internal readonly record struct ValidationRuleSpec(
   ValidationRuleKindSpec Kind,
   string? Code,
   string? Message,
   byte Severity,
   string? RuleSet,
   ConditionMemberSpec WhenCondition,
   ConditionMemberSpec UnlessCondition,
   string? Arg1,
   string? Arg2,
   int IntArg1,
   int IntArg2,
   long LongArg1,
   bool BoolArg1,
   bool BoolArg2,
   bool BoolArg3,
   string? TargetPropertyName,
   ValueCategorySpec TargetPropertyCategory,
   WrapperKindSpec TargetPropertyWrapper,
   NullableKindSpec TargetPropertyNullable,
   SequenceArray<string> Values);
