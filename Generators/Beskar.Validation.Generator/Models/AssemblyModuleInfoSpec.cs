namespace Beskar.Validation.Generator.Models;

internal readonly record struct AssemblyModuleInfoSpec(
   string ModuleName,
   string AssemblyPrefix,
   int DependencyDepth,
   bool ExposesInternals);
