namespace Beskar.Validation.Generator.Models;

internal readonly record struct WrapperJsonTypeSpec(
   WrapperKindSpec WrapperKind,
   string InnerFullTypeName,
   bool IsPublic,
   string? TypeSafeIdUnderlyingTypeName = null);
