using Beskar.Validation.Generator.Helpers.Memory;

namespace Beskar.Validation.Generator.Models;

internal readonly record struct AssemblyRegistrationSpec(
   AssemblyModuleInfoSpec ModuleInfo,
   SequenceArray<TypeRegistrationSpec> Registrations,
   SequenceArray<WrapperJsonTypeSpec> UniqueJsonWrappers);
