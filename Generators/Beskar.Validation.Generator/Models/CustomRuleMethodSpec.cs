namespace Beskar.Validation.Generator.Models;

internal readonly record struct CustomRuleMethodSpec(
   string MethodName,
   string PropertyName,
   string DisplayName,
   CustomMethodKindSpec Kind,
   bool IsStatic,
   string? Code,
   string? Message,
   byte Severity,
   string? RuleSet,
   ConditionMemberSpec WhenCondition,
   ConditionMemberSpec UnlessCondition);
