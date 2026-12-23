using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Beskar.Validation.Generator.Tests;

public sealed class GeneratorComprehensiveMatrixTests
{
   [Test]
   [Arguments("[Email]", "int", "0")]
   [Arguments("[Url]", "decimal", "0m")]
   [Arguments("[Hostname]", "bool", "false")]
   [Arguments("[IpAddress]", "int", "0")]
   [Arguments("[PhoneNumber]", "long", "0L")]
   [Arguments("[CreditCard]", "int", "0")]
   [Arguments("[Iban]", "int", "0")]
   [Arguments("[Range(1, 10)]", "string", "\"\"")]
   [Arguments("[Min(1)]", "string", "\"\"")]
   [Arguments("[Max(10)]", "string", "\"\"")]
   [Arguments("[Finite]", "int", "0")]
   [Arguments("[InPast]", "string", "\"\"")]
   [Arguments("[InFuture]", "int", "0")]
   [Arguments("[MinAge(18)]", "int", "0")]
   [Arguments("[MaxAge(99)]", "string", "\"\"")]
   [Arguments("[DefinedEnum]", "string", "\"\"")]
   [Arguments("[ValidTypeSafeId]", "System.Guid", "default")]
   [Arguments("[UniqueItems]", "int", "0")]
   [Arguments("[ItemEmail]", "System.Collections.Generic.List<int>", "[]")]
   [Arguments("[ItemRange(1, 5)]", "System.Collections.Generic.List<string>", "[]")]
   [Arguments("[MustBeSpecified]", "string", "\"\"")]
   [Arguments("[PrecisionScale(5, 2)]", "int", "0")]
   [Arguments("[MultipleOf(2)]", "string", "\"\"")]
   [Arguments("[NotEmpty]", "int", "0")]
   public async Task EmitsBv0003ForEveryInapplicableAttributeAndMemberTypePair(string attribute, string memberType, string initializer)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      public sealed partial class Model
      {
         {{attribute}}
         public {{memberType}} Target { get; set; } = {{initializer}};
      }
      """;

      await AssertDiagnostic(src, "BV0003");
   }

   [Test]
   [Arguments("[Length(10, 5)]", "string", "\"\"")]
   [Arguments("[Length(-1, 5)]", "string", "\"\"")]
   [Arguments("[MinLength(-1)]", "string", "\"\"")]
   [Arguments("[MaxLength(-1)]", "string", "\"\"")]
   [Arguments("[ExactLength(-1)]", "string", "\"\"")]
   [Arguments("[PrecisionScale(0, 0)]", "decimal", "0m")]
   [Arguments("[PrecisionScale(4, 5)]", "decimal", "0m")]
   [Arguments("[PrecisionScale(5, -1)]", "decimal", "0m")]
   [Arguments("[WithinPast(-1)]", "System.DateTimeOffset", "default")]
   [Arguments("[WithinFuture(-1)]", "System.DateTimeOffset", "default")]
   [Arguments("[MinAge(-1)]", "System.DateOnly", "default")]
   [Arguments("[MaxAge(-1)]", "System.DateOnly", "default")]
   [Arguments("[ItemLength(5, 2)]", "System.Collections.Generic.List<string>", "[]")]
   [Arguments("[ItemRange(10, 2)]", "System.Collections.Generic.List<int>", "[]")]
   [Arguments("[GuidFormat(Version = 9)]", "string", "\"\"")]
   [Arguments("[MultipleOf(0)]", "int", "0")]
   [Arguments("[AllowedValues]", "string", "\"\"")]
   [Arguments("[DisallowedValues]", "string", "\"\"")]
   public async Task EmitsBv0004ForEveryInvalidRuleConfiguration(string attribute, string memberType, string initializer)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      public sealed partial class Model
      {
         {{attribute}}
         public {{memberType}} Target { get; set; } = {{initializer}};
      }
      """;

      await AssertDiagnostic(src, "BV0004");
   }

   [Test]
   [Arguments("[NotEqualToProperty(\"Missing\")]")]
   [Arguments("[GreaterThanProperty(\"Missing\")]")]
   [Arguments("[GreaterThanOrEqualToProperty(\"Missing\")]")]
   [Arguments("[LessThanProperty(\"Missing\")]")]
   [Arguments("[LessThanOrEqualToProperty(\"Missing\")]")]
   [Arguments("[RequiredIf(\"Missing\", true)]")]
   [Arguments("[RequiredUnless(\"Missing\", true)]")]
   [Arguments("[ProhibitedIf(\"Missing\", true)]")]
   public async Task EmitsBv0005ForEveryCrossFieldRuleTargetingMissingProperty(string attribute)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      public sealed partial class Model
      {
         {{attribute}}
         public string? Value { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0005");
   }

   [Test]
   [Arguments("When = \"MissingFlag\"", "public bool Other => true;")]
   [Arguments("Unless = \"MissingFlag\"", "public bool Other => true;")]
   [Arguments("When = \"CheckWithArg\"", "public bool CheckWithArg(int x) => x > 0;")]
   [Arguments("When = \"VoidMethod\"", "public void VoidMethod() { }")]
   [Arguments("When = \"IntField\"", "public int IntField = 1;")]
   public async Task EmitsBv0006ForInvalidWhenAndUnlessConditionMembers(string clause, string memberDecl)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      public sealed partial class Model
      {
         {{memberDecl}}
         [Required({{clause}})]
         public string? Value { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0006");
   }

   [Test]
   [Arguments("public int BadReturn() => 1;")]
   [Arguments("public bool BadParamCount(string a, string b) => true;")]
   [Arguments("public bool BadParamType(int wrong) => true;")]
   public async Task EmitsBv0007ForInvalidCustomRuleMethodSignatures(string methodDecl)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      public sealed partial class Model
      {
         [CustomRule("Check")]
         public string Value { get; set; } = "";
         {{methodDecl.Replace("BadReturn", "Check").Replace("BadParamCount", "Check").Replace("BadParamType", "Check")}}
      }
      """;

      await AssertDiagnostic(src, "BV0007");
   }

   [Test]
   [Arguments("[Pattern(\"\")]")]
   [Arguments("[Pattern(\"^a$\", TimeoutMilliseconds = 0)]")]
   [Arguments("[Pattern(\"^a$\", TimeoutMilliseconds = -10)]")]
   [Arguments("[Pattern(\"^a$\", Options = System.Text.RegularExpressions.RegexOptions.NonBacktracking | System.Text.RegularExpressions.RegexOptions.Compiled)]")]
   [Arguments("[Pattern(\"^a$\", Options = System.Text.RegularExpressions.RegexOptions.NonBacktracking | System.Text.RegularExpressions.RegexOptions.ECMAScript)]")]
   public async Task EmitsBv0009ForInvalidRegexPatternsTimeoutsAndOptions(string attribute)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      public sealed partial class Model
      {
         {{attribute}}
         public string Value { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0009");
   }

   [Test]
   [Arguments("[AtLeastOneRequired(\"A\")]")]
   [Arguments("[AtLeastOneRequired(\"A\", \"Missing\")]")]
   [Arguments("[AtLeastOneRequired(\"A\", \"A\")]")]
   [Arguments("[MutuallyExclusive(\"A\", \"Missing\")]")]
   [Arguments("[AllOrNone(\"A\")]")]
   [Arguments("[AllOrNone(\"A\", \"Missing\")]")]
   public async Task EmitsBv0014ForInvalidCrossFieldGroupAttributes(string groupAttribute)
   {
      var src = $$"""
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      [Validate]
      {{groupAttribute}}
      public sealed partial class Model
      {
         public string? A { get; set; }
         public string? B { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0014");
   }

   [Test]
   public async Task EmitsBv0001WhenEnclosingTypeIsNotPartial()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      public sealed class NonPartialOuter
      {
         [Validate]
         public sealed partial class PartialInner
         {
            [Required]
            public string Name { get; set; } = "";
         }
      }
      """;

      await AssertDiagnostic(src, "BV0001");
   }

   [Test]
   public async Task EmitsBv0012WarningForValidateEachOnNonValidatableElementType()
   {
      var src = """
      using System.Collections.Generic;
      using Beskar.Validation.Contracts.Attributes;
      namespace DiagMatrix;
      public sealed class PlainItem { public string X { get; set; } = ""; }
      [Validate]
      public sealed partial class ContainerDto
      {
         [ValidateEach]
         public List<PlainItem> Items { get; set; } = [];
      }
      """;

      await AssertDiagnostic(src, "BV0012", DiagnosticSeverity.Warning);
   }

   [Test]
   public async Task CompilesAllValidTypeShapesWithZeroDiagnosticsAndErrors()
   {
      var src = """
      using System.Text.Json.Serialization;
      using Beskar.Validation.Contracts.Attributes;
      namespace Shapes;

      [Validate(UseJsonPropertyNames = true)]
      public sealed partial class JsonNamedClass
      {
         [Required]
         [JsonPropertyName("full_name")]
         public string FullName { get; set; } = "Din";
      }

      [Validate(RegisterInDi = false)]
      public partial struct MutableStruct
      {
         [Range(1, 10)]
         public int Value;
      }

      [Validate]
      public readonly partial struct ReadonlyStruct
      {
         [Required]
         public string Name { get; init; }
      }

      [Validate]
      public sealed partial record RecordClass([property: Required] string Code);

      [Validate]
      public partial record struct RecordStruct([property: Positive] int Count);

      [Validate]
      public readonly partial record struct ReadonlyRecordStruct([property: Email] string Email);

      public partial class OuterContainer
      {
         public partial class MiddleContainer
         {
            [Validate(AutoValidateNested = false)]
            public sealed partial class DeepInner
            {
               public JsonNamedClass? SkippedAutoNested { get; set; }
               [Required]
               public string Tag { get; set; } = "v1";
            }
         }
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([src]);
      var runResult = GeneratorTestHarness.RunGenerator(compilation, out var updated, out var genDiags);

      await Assert.That(genDiags.IsEmpty).IsTrue();
      await Assert.That(runResult.GeneratedTrees.Length).IsGreaterThanOrEqualTo(7);

      var errors = updated.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
      await Assert.That(errors.Length).IsEqualTo(0);

      var regTree = runResult.GeneratedTrees.FirstOrDefault(static t => t.FilePath.Contains("ValidationRegistrations", StringComparison.Ordinal));
      await Assert.That(regTree).IsNotNull();
      var regText = regTree!.GetText().ToString();
      await Assert.That(regText.Contains("MutableStruct", StringComparison.Ordinal)).IsFalse();
      await Assert.That(regText.Contains("JsonNamedClass", StringComparison.Ordinal)).IsTrue();
   }

   [Test]
   public async Task IncrementalEditingOneModelKeepsSiblingModelPipelineCached()
   {
      var modelA = """
      using Beskar.Validation.Contracts.Attributes;
      namespace CacheTest;
      [Validate]
      public sealed partial class ModelA
      {
         [Required]
         public string Name { get; set; } = "A";
      }
      """;

      var modelB = """
      using Beskar.Validation.Contracts.Attributes;
      namespace CacheTest;
      [Validate]
      public sealed partial class ModelB
      {
         [MinLength(3)]
         public string Code { get; set; } = "ABC";
      }
      """;

      var modelBEdited = """
      using Beskar.Validation.Contracts.Attributes;
      namespace CacheTest;
      [Validate]
      public sealed partial class ModelB
      {
         [MinLength(5)]
         public string Code { get; set; } = "ABCDE";
      }
      """;

      var (_, second) = GeneratorTestHarness.RunIncrementalEdit([modelA, modelB], editIndex: 1, modelBEdited);
      var tracked = second.Results[0].TrackedOutputSteps;

      var cachedOutputs = 0;
      var modifiedOutputs = 0;

      foreach (var step in tracked.Values.SelectMany(static list => list))
      {
         foreach (var output in step.Outputs)
         {
            if (output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
            {
               cachedOutputs++;
            }
            else if (output.Reason == IncrementalStepRunReason.Modified)
            {
               modifiedOutputs++;
            }
         }
      }

      await Assert.That(cachedOutputs).IsGreaterThan(0);
      await Assert.That(modifiedOutputs).IsGreaterThan(0);
   }

   [Test]
   public async Task CompilesCleanlyWithNullableDisabledAcrossComplexRules()
   {
      var src = """
      using System.Collections.Generic;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Models;
      namespace NullableOff;
      [Validate]
      public sealed partial class LegacyDto
      {
         [Required, Email]
         public string Email { get; set; }

         [ItemNotEmpty, UniqueItems]
         public List<string> Tags { get; set; }

         [MustBeSpecified]
         public Patch<string> Note { get; set; }
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([src], nullable: NullableContextOptions.Disable);
      GeneratorTestHarness.RunGenerator(compilation, out var updated, out var genDiags);

      await Assert.That(genDiags.IsEmpty).IsTrue();
      var errors = updated.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
      await Assert.That(errors.Length).IsEqualTo(0);
   }

   private static async Task AssertDiagnostic(
      string source,
      string expectedId,
      DiagnosticSeverity expectedSeverity = DiagnosticSeverity.Error)
   {
      var compilation = GeneratorTestHarness.CreateCompilation([source]);
      GeneratorTestHarness.RunGenerator(compilation, out _, out var diagnostics);

      var found = false;

      for (var i = 0; i < diagnostics.Length; i++)
      {
         if (diagnostics[i].Id == expectedId && diagnostics[i].Severity == expectedSeverity)
         {
            found = true;
            break;
         }
      }

      await Assert.That(found).IsTrue();
   }
}
