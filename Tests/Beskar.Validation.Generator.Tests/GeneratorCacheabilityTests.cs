using System.Collections;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator.Tests;

public sealed class GeneratorCacheabilityTests
{
   [Test]
   public async Task UnrelatedFileEditHitsCachedForUnaffectedValidatedTypes()
   {
      var modelA = """
      using Beskar.Validation.Contracts.Attributes;

      namespace Sample;

      [Validate]
      public sealed partial record ModelA([Required, Email] string Email);
      """;

      var unrelated = """
      namespace Sample;

      public sealed class HelperClass
      {
         public int Value => 1;
      }
      """;

      var unrelatedEdited = """
      namespace Sample;

      public sealed class HelperClass
      {
         public int Value => 42;
         public string Extra => "changed";
      }
      """;

      var (_, second) = GeneratorTestHarness.RunIncrementalEdit([modelA, unrelated], 1, unrelatedEdited);
      var result = second.Results[0];

      await Assert.That(result.TrackedSteps.TryGetValue("ValidatedTypeModel", out var modelSteps)).IsTrue();
      await Assert.That(modelSteps.Length).IsGreaterThan(0);

      for (var i = 0; i < modelSteps.Length; i++)
      {
         var outputs = modelSteps[i].Outputs;

         for (var j = 0; j < outputs.Length; j++)
         {
            var reason = outputs[j].Reason;
            await Assert.That(reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged).IsTrue();
         }
      }

      var foundCachedOutput = false;

      foreach (var pair in result.TrackedOutputSteps)
      {
         var outputSteps = pair.Value;

         for (var i = 0; i < outputSteps.Length; i++)
         {
            var outputs = outputSteps[i].Outputs;

            for (var j = 0; j < outputs.Length; j++)
            {
               if (outputs[j].Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
               {
                  foundCachedOutput = true;
               }
            }
         }
      }

      await Assert.That(foundCachedOutput).IsTrue();
   }

   [Test]
   public async Task EditingOneValidatedTypeDoesNotInvalidateSiblingValidatedType()
   {
      var modelA = """
      using Beskar.Validation.Contracts.Attributes;

      namespace Sample;

      [Validate]
      public sealed partial record ModelA([Required] string Name);
      """;

      var modelB = """
      using Beskar.Validation.Contracts.Attributes;

      namespace Sample;

      [Validate]
      public sealed partial record ModelB([Range(1, 10)] int Count);
      """;

      var modelBEdited = """
      using Beskar.Validation.Contracts.Attributes;

      namespace Sample;

      [Validate]
      public sealed partial record ModelB([Range(1, 999)] int Count);
      """;

      var (_, second) = GeneratorTestHarness.RunIncrementalEdit([modelA, modelB], 1, modelBEdited);
      var result = second.Results[0];

      await Assert.That(result.TrackedSteps.TryGetValue("ValidatedTypeModel", out var modelSteps)).IsTrue();

      var cachedCount = 0;
      var modifiedCount = 0;

      for (var i = 0; i < modelSteps.Length; i++)
      {
         var outputs = modelSteps[i].Outputs;

         for (var j = 0; j < outputs.Length; j++)
         {
            if (outputs[j].Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
            {
               cachedCount++;
            }
            else if (outputs[j].Reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New)
            {
               modifiedCount++;
            }
         }
      }

      await Assert.That(cachedCount).IsGreaterThanOrEqualTo(1);
      await Assert.That(modifiedCount).IsEqualTo(1);
   }

   [Test]
   public async Task PipelineModelsContainZeroForbiddenRoslynTypesOrReferenceComparedCollections()
   {
      var source = """
      using System.Collections.Generic;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Models;

      namespace Sample;

      [Validate]
      [MutuallyExclusive(nameof(A), nameof(B))]
      public sealed partial class ComplexDto
      {
         [Required, Email]
         public string Email { get; set; } = string.Empty;

         [Range(1, 100)]
         public Patch<int> Age { get; set; }

         public string? A { get; set; }

         public string? B { get; set; }

         [ItemLength(1, 10)]
         public List<string>? Tags { get; set; }
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([source]);
      var run = GeneratorTestHarness.RunGenerator(compilation, out _, out _, trackSteps: true);
      var steps = run.Results[0].TrackedSteps;

      var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);

      foreach (var pair in steps)
      {
         if (pair.Key is not ("ValidatedTypeModel" or "ValidatedTypeTransform" or "AssemblyRegistrationModel" or "AssemblyModuleInfo"))
         {
            continue;
         }

         for (var i = 0; i < pair.Value.Length; i++)
         {
            var outputs = pair.Value[i].Outputs;

            for (var j = 0; j < outputs.Length; j++)
            {
               await AssertNoForbiddenTypes(outputs[j].Value, visited, pair.Key);
            }
         }
      }
   }

   [Test]
   public async Task NonValidatedTypesAreSkippedWithoutGeneratingOutputs()
   {
      var plain = """
      namespace Sample;

      public sealed class PlainDto
      {
         public string Name { get; set; } = string.Empty;
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([plain]);
      var run = GeneratorTestHarness.RunGenerator(compilation, out _, out var diagnostics, trackSteps: true);

      await Assert.That(diagnostics.Length).IsEqualTo(0);
      await Assert.That(run.GeneratedTrees.Length).IsEqualTo(0);
   }

   [Test]
   public async Task EditingPlainBaseClassInvalidatesDerivedWithoutInvalidatingSibling()
   {
      var baseSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Sample;
      public abstract class PlainBase
      {
         [Required]
         public virtual string Title { get; set; } = "";
      }
      """;

      var baseSrcEdited = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Sample;
      public abstract class PlainBase
      {
         [Required, MinLength(3)]
         public virtual string Title { get; set; } = "";
      }
      """;

      var derivedSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Sample;
      [Validate]
      public sealed partial class DerivedModel : PlainBase
      {
         [MaxLength(50)]
         public override string Title { get; set; } = "";
      }
      """;

      var siblingSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Sample;
      [Validate]
      public sealed partial record UnrelatedSibling([Required] string Code);
      """;

      var (_, second) = GeneratorTestHarness.RunIncrementalEdit([baseSrc, derivedSrc, siblingSrc], 0, baseSrcEdited);
      var result = second.Results[0];

      await Assert.That(result.TrackedSteps.TryGetValue("ValidatedTypeModel", out var modelSteps)).IsTrue();

      var cachedCount = 0;
      var modifiedCount = 0;

      for (var i = 0; i < modelSteps.Length; i++)
      {
         var outputs = modelSteps[i].Outputs;

         for (var j = 0; j < outputs.Length; j++)
         {
            if (outputs[j].Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
            {
               cachedCount++;
            }
            else if (outputs[j].Reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New)
            {
               modifiedCount++;
            }
         }
      }

      await Assert.That(cachedCount).IsEqualTo(1);
      await Assert.That(modifiedCount).IsEqualTo(1);
   }

   private static async Task AssertNoForbiddenTypes(object? value, HashSet<object> visited, string path)
   {
      if (value is null)
      {
         return;
      }

      var type = value.GetType();

      if (type.IsPrimitive || type == typeof(string) || type.IsEnum || type == typeof(decimal))
      {
         return;
      }

      if (!type.IsValueType && !visited.Add(value))
      {
         return;
      }

      var isForbiddenRoslyn = typeof(ISymbol).IsAssignableFrom(type)
         || typeof(SyntaxNode).IsAssignableFrom(type)
         || typeof(SemanticModel).IsAssignableFrom(type)
         || typeof(Location).IsAssignableFrom(type)
         || typeof(Compilation).IsAssignableFrom(type);

      await Assert.That(isForbiddenRoslyn).IsFalse();

      var isForbiddenCollection = type.IsArray
         || (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>) || type.GetGenericTypeDefinition() == typeof(Dictionary<,>)));

      if (type.FullName is not null && type.FullName.Contains("SequenceArray", StringComparison.Ordinal))
      {
         var arrProp = type.GetProperty("Array", BindingFlags.Public | BindingFlags.Instance);
         var arr = arrProp?.GetValue(value) as IEnumerable;

         if (arr is not null)
         {
            foreach (var elem in arr)
            {
               await AssertNoForbiddenTypes(elem, visited, path + "[]");
            }
         }

         return;
      }

      await Assert.That(isForbiddenCollection).IsFalse();

      var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

      for (var i = 0; i < fields.Length; i++)
      {
         var fieldVal = fields[i].GetValue(value);
         await AssertNoForbiddenTypes(fieldVal, visited, path + "." + fields[i].Name);
      }
   }
}
