namespace Beskar.Validation.Generator.Models;

internal readonly record struct CrossFieldMemberRefSpec(
   string MemberName,
   string DisplayName,
   WrapperKindSpec WrapperKind,
   NullableKindSpec NullableKind,
   ValueCategorySpec ValueCategory);
