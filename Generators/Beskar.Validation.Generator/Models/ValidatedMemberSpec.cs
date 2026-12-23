using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Models;

internal readonly record struct ValidatedMemberSpec(
   string MemberName,
   string DisplayName,
   string FullTypeName,
   string UnwrappedTypeName,
   WrapperKindSpec WrapperKind,
   NullableKindSpec NullableKind,
   ValueCategorySpec ValueCategory,
   string? TypeSafeIdUnderlyingTypeName,
   string? FastEnumNamespace,
   bool IsSensitive,
   bool AllowExplicitNull,
   bool SkipValidation,
   bool IsValidatableNested,
   bool AutoValidateNested,
   string? CollectionElementTypeName,
   ValueCategorySpec CollectionElementCategory,
   NullableKindSpec CollectionElementNullableKind,
   bool CollectionElementIsValidatable,
   string? CollectionElementFastEnumNamespace,
   string? CollectionElementTypeSafeIdUnderlyingTypeName,
   SequenceArray<EnumMemberInfoSpec> CollectionElementEnumMembers,
   ulong CollectionElementFlagsMask,
   string? DictionaryKeyTypeName,
   SequenceArray<EnumMemberInfoSpec> EnumMembers,
   ulong FlagsAllBitsMask,
   SequenceArray<ValidationRuleSpec> Rules,
   SequenceArray<CustomRuleMethodSpec> CustomRules);
