using System.Collections.Immutable;
using System.Reflection;
using Beskar.Memory.Code.EnumGenerator.Attributes;
using Beskar.Memory.Code.TypeIdGenerator.Attributes;
using Beskar.Memory.Results;
using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Beskar.Validation.Generator.Tests;

internal static class GeneratorTestHarness
{
   private static readonly MetadataReference[] BaseReferences = BuildBaseReferences();

   public static CSharpCompilation CreateCompilation(
      string[] sources,
      string assemblyName = "TestConsumer",
      NullableContextOptions nullable = NullableContextOptions.Enable,
      IEnumerable<MetadataReference>? extraReferences = null)
   {
      var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
      var trees = new SyntaxTree[sources.Length];

      for (var i = 0; i < sources.Length; i++)
      {
         trees[i] = CSharpSyntaxTree.ParseText(sources[i], parseOptions, path: $"File{i}.cs");
      }

      var refs = extraReferences is null
         ? BaseReferences
         : [.. BaseReferences, .. extraReferences];

      return CSharpCompilation.Create(
         assemblyName,
         trees,
         refs,
         new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: nullable));
   }

   public static GeneratorDriverRunResult RunGenerator(
      CSharpCompilation compilation,
      out CSharpCompilation outputCompilation,
      out ImmutableArray<Diagnostic> diagnostics,
      bool trackSteps = true)
   {
      var generator = new ValidationGenerator().AsSourceGenerator();
      var driver = CSharpGeneratorDriver.Create(
         generators: [generator],
         parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options,
         driverOptions: new GeneratorDriverOptions(
            disabledOutputs: IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: trackSteps));

      driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(
         compilation,
         out var updated,
         out diagnostics);

      outputCompilation = (CSharpCompilation)updated;
      return driver.GetRunResult();
   }

   public static (GeneratorDriverRunResult FirstRun, GeneratorDriverRunResult SecondRun) RunIncrementalEdit(
      string[] initialSources,
      int editIndex,
      string updatedSource)
   {
      var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
      var compilation = CreateCompilation(initialSources);
      var generator = new ValidationGenerator().AsSourceGenerator();

      GeneratorDriver driver = CSharpGeneratorDriver.Create(
         generators: [generator],
         parseOptions: parseOptions,
         driverOptions: new GeneratorDriverOptions(
            disabledOutputs: IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true));

      driver = driver.RunGenerators(compilation);
      var first = driver.GetRunResult();

      var oldTree = compilation.SyntaxTrees[editIndex];
      var newTree = CSharpSyntaxTree.ParseText(updatedSource, parseOptions, path: oldTree.FilePath);
      var updatedCompilation = compilation.ReplaceSyntaxTree(oldTree, newTree);

      driver = driver.RunGenerators(updatedCompilation);
      var second = driver.GetRunResult();

      return (first, second);
   }

   private static MetadataReference[] BuildBaseReferences()
   {
      var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

      if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
      {
         foreach (var p in tpa.Split(Path.PathSeparator))
         {
            if (!string.IsNullOrEmpty(p) && File.Exists(p))
            {
               paths.Add(p);
            }
         }
      }

      AddAssemblyPath(paths, typeof(ValidateAttribute).Assembly);
      AddAssemblyPath(paths, typeof(ValidationRunner).Assembly);
      AddAssemblyPath(paths, typeof(Result<,>).Assembly);
      AddAssemblyPath(paths, typeof(FastEnumAttribute).Assembly);
      AddAssemblyPath(paths, typeof(TypeSafeIdAttribute).Assembly);

      var refs = new List<MetadataReference>(paths.Count);

      foreach (var p in paths)
      {
         refs.Add(MetadataReference.CreateFromFile(p));
      }

      return refs.ToArray();
   }

   private static void AddAssemblyPath(HashSet<string> paths, Assembly assembly)
   {
      if (!string.IsNullOrEmpty(assembly.Location) && File.Exists(assembly.Location))
      {
         paths.Add(assembly.Location);
      }
   }
}
