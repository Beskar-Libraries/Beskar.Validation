using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Models;

internal readonly record struct TypeRegistrationSpec(
   string FullTypeName,
   bool IsPublic,
   bool IsOpenGeneric,
   bool RegisterInDi,
   SequenceArray<WrapperJsonTypeSpec> WrapperJsonTypes);
