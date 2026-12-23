namespace Beskar.Validation.Generator.Models;

internal readonly record struct ContainingTypeSpec(
   TypeKindSpec Kind,
   string Accessibility,
   string Name,
   string TypeParameters);
