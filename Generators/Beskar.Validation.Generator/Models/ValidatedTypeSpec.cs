using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Models;

internal readonly record struct ValidatedTypeSpec(
   string HintName,
   string? Namespace,
   string Accessibility,
   string TypeName,
   string TypeParameters,
   string FullTypeName,
   TypeKindSpec TypeKind,
   bool IsSealed,
   bool IsAbstract,
   bool IsPublic,
   bool IsOpenGeneric,
   bool RegisterInDi,
   bool ImplementsCustomValidatable,
   bool HasValidatedBaseType,
   bool BaseHasOverridableValidate,
   bool BaseDeclaresInstanceValidate,
   string? ValidatedBaseFullTypeName,
   byte DefaultFailureMode,
   bool HasExplicitDefaultFailureMode,
   SequenceArray<ContainingTypeSpec> ContainingTypes,
   SequenceArray<string> RequiredUsingNamespaces,
   SequenceArray<ValidatedMemberSpec> Members,
   SequenceArray<CrossFieldGroupSpec> CrossFieldGroups,
   SequenceArray<CustomRuleMethodSpec> TypeCustomRules,
   SequenceArray<WrapperJsonTypeSpec> WrapperJsonTypes);
