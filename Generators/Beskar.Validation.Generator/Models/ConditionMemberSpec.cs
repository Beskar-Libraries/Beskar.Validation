namespace Beskar.Validation.Generator.Models;

internal readonly record struct ConditionMemberSpec(
   bool HasValue,
   string Name,
   bool IsMethod,
   bool IsStatic);
