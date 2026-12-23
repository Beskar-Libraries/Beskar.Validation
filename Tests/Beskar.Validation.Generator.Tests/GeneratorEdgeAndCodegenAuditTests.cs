using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Beskar.Validation.Generator.Tests;

public sealed class GeneratorEdgeAndCodegenAuditTests
{
   [Test]
   public async Task PrivateNestedValidatedTypeAndPrivatePatchInnerTypeCompileCleanly()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Models;

      namespace AuditGen;

      public sealed partial class OuterHost
      {
         private sealed class PrivatePayload
         {
            public string Value { get; set; } = string.Empty;
         }

         [Validate]
         private sealed partial class SecretInnerModel
         {
            [Required]
            public string Name { get; set; } = string.Empty;
         }

         [Validate]
         public sealed partial class WrapperHolder
         {
            private Patch<PrivatePayload> InternalData { get; set; }

            [Required]
            public string Label { get; set; } = string.Empty;
         }
      }
      """;

      await AssertCompilesCleanly(src);
   }

   [Test]
   public async Task NegativeBoundsAndConstantsForHalfInt128AndSignedEnumsCompileCleanly()
   {
      var src = """
      using System;
      using Beskar.Validation.Contracts.Attributes;

      namespace AuditGen;

      public enum SignedStatus : int
      {
         Failed = -1,
         Unknown = 0,
         Ok = 1
      }

      [Validate]
      public sealed partial class NegativeNumericDto
      {
         [Range(-10.5, 10.5)]
         [AllowedValues(-1.5, 0.0, 1.5)]
         public Half Ratio { get; set; }

         [Range(-100, 100)]
         public Int128 BigDelta { get; set; }

         [AllowedValues(SignedStatus.Failed, SignedStatus.Ok)]
         public SignedStatus Status { get; set; }

         [RequiredIf(nameof(Status), SignedStatus.Failed)]
         public string? FailureReason { get; set; }
      }
      """;

      await AssertCompilesCleanly(src);
   }

   [Test]
   public async Task SpecialFloatingConstantsAndInvalidLiteralsEmitDiagnosticsWithoutBrokenCode()
   {
      var nanSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class NanAllowedDto
      {
         [AllowedValues(double.NaN)]
         public double Score { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(nanSrc, "BV0004");

      var floatOverflowSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class FloatOverflowDto
      {
         [Range("0", "1e100")]
         public float Ratio { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(floatOverflowSrc, "BV0011");

      var invertedLargeDoubleSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class InvertedLargeDoubleDto
      {
         [Range("1e50", "1e40")]
         public double Magnitude { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(invertedLargeDoubleSrc, "BV0004");

      var formattedDecimalSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class FormattedDecimalDto
      {
         [Range(" 1,000 ", " 2,000 ")]
         public decimal Amount { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(formattedDecimalSrc, "BV0011");

      var nullValueTypeAllowedSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class NullIntAllowedDto
      {
         [AllowedValues(null!)]
         public int Count { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(nullValueTypeAllowedSrc, "BV0004");

      var incompatibleGuidAllowedSrc = """
      using System;
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class BadGuidAllowedDto
      {
         [AllowedValues(123)]
         public Guid Id { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(incompatibleGuidAllowedSrc, "BV0004");

      var negativeToleranceSrc = """
      using System;
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class NegativeToleranceDto
      {
         [InPast(ToleranceSeconds = -5)]
         public DateTimeOffset CreatedAt { get; set; }
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(negativeToleranceSrc, "BV0004");
   }

   [Test]
   public async Task UnicodeLineSeparatorCharConstantCompilesCleanly()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;

      namespace AuditGen;

      [Validate]
      public sealed partial class CharLiteralDto
      {
         [DisallowedValues('\u2028', '\u2029', '\u0085')]
         public char Separator { get; set; }
      }
      """;

      await AssertCompilesCleanly(src);
   }

   [Test]
   public async Task DerivedDefaultFailureModeCompilesWithoutHidingWarningAndAllowsResettingToCollectAll()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Enums;

      namespace AuditGen;

      [Validate(DefaultFailureMode = ValidationFailureMode.FailFast)]
      public partial class FailFastBaseDto
      {
         [Required]
         public string First { get; set; } = string.Empty;
      }

      [Validate(DefaultFailureMode = ValidationFailureMode.FailFastPerMember)]
      public sealed partial class MemberFastDerivedDto : FailFastBaseDto
      {
         [Required]
         public string Second { get; set; } = string.Empty;
      }

      [Validate(DefaultFailureMode = ValidationFailureMode.CollectAll)]
      public sealed partial class CollectAllDerivedDto : FailFastBaseDto
      {
         [Required]
         public string Second { get; set; } = string.Empty;
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([src]);
      GeneratorTestHarness.RunGenerator(compilation, out var outputCompilation, out var genDiagnostics);

      await Assert.That(string.Join(" | ", genDiagnostics.Select(static d => d.ToString()))).IsEqualTo(string.Empty);

      var compileDiags = outputCompilation.GetDiagnostics();
      var badDiags = new List<Diagnostic>();

      for (var i = 0; i < compileDiags.Length; i++)
      {
         if (compileDiags[i].Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
         {
            badDiags.Add(compileDiags[i]);
         }
      }

      await Assert.That(string.Join(" | ", badDiags.Select(static d => d.ToString()))).IsEqualTo(string.Empty);

      using var peStream = new MemoryStream();
      var emit = outputCompilation.Emit(peStream);
      await Assert.That(emit.Success).IsTrue();

      var asm = System.Reflection.Assembly.Load(peStream.ToArray());
      var derivedType = asm.GetType("AuditGen.CollectAllDerivedDto")!;
      var modeProp = derivedType.GetProperty("DefaultFailureMode", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)!;
      var actualMode = modeProp.GetValue(null);

      await Assert.That(actualMode).IsEqualTo(Beskar.Validation.Contracts.Enums.ValidationFailureMode.CollectAll);
   }

   [Test]
   public async Task StaticCrossFieldTargetAndPrivateUniqueKeyEmitDiagnosticsWithoutCompileErrors()
   {
      var staticTargetSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      [Validate]
      public sealed partial class StaticTargetDto
      {
         public static string ExpectedCode => "ABC";

         [EqualToProperty(nameof(ExpectedCode))]
         public string Code { get; set; } = string.Empty;
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(staticTargetSrc, "BV0005");

      var privateKeySrc = """
      using System.Collections.Generic;
      using Beskar.Validation.Contracts.Attributes;
      namespace AuditGen;
      public sealed class EntryWithPrivateKey
      {
         private string SecretKey { get; } = string.Empty;
      }
      [Validate]
      public sealed partial class PrivateUniqueKeyDto
      {
         [UniqueItems(KeyProperty = "SecretKey")]
         public List<EntryWithPrivateKey> Items { get; set; } = [];
      }
      """;

      await AssertDiagnosticAndNoCompileErrors(privateKeySrc, "BV0010");
   }

   [Test]
   public async Task KeywordNamespaceTypeParametersAndAritySimilarTypeNamesCompileCleanly()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;

      namespace AuditGen.@class.@event;

      [Validate]
      public sealed partial class Container<@event>
      {
         [Required]
         public string Name { get; set; } = string.Empty;
      }

      [Validate]
      public sealed partial class Item_1
      {
         [Required]
         public string Name { get; set; } = string.Empty;
      }

      [Validate]
      public sealed partial class Item<T>
      {
         [Required]
         public string Name { get; set; } = string.Empty;
      }
      """;

      await AssertCompilesCleanly(src);
   }

   [Test]
   public async Task NegativeFlagsEnumValidatesWithoutOverflowUnderCheckedArithmetic()
   {
      var src = """
      using System;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Engine;

      namespace AuditGen;

      [Flags]
      public enum SignedBitFlags : int
      {
         None = 0,
         Read = 1,
         HighBit = unchecked((int)0x80000000)
      }

      [Validate]
      public sealed partial class CheckedEnumDto
      {
         [DefinedEnum]
         public SignedBitFlags Flags { get; set; }
      }

      public static class CheckedRunner
      {
         public static bool CheckHighBit()
         {
            var dto = new CheckedEnumDto { Flags = SignedBitFlags.HighBit | SignedBitFlags.Read };
            return dto.IsValid();
         }
      }
      """;

      var baseComp = GeneratorTestHarness.CreateCompilation([src]);
      var checkedComp = baseComp.WithOptions(baseComp.Options.WithOverflowChecks(true));
      GeneratorTestHarness.RunGenerator(checkedComp, out var outputCompilation, out var genDiagnostics);

      await Assert.That(string.Join(" | ", genDiagnostics.Select(static d => d.ToString()))).IsEqualTo(string.Empty);

      using var peStream = new MemoryStream();
      var emit = outputCompilation.Emit(peStream);
      await Assert.That(emit.Success).IsTrue();

      var asm = System.Reflection.Assembly.Load(peStream.ToArray());
      var runner = asm.GetType("AuditGen.CheckedRunner")!;
      var valid = (bool)runner.GetMethod("CheckHighBit", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;

      await Assert.That(valid).IsTrue();
   }

   [Test]
   public async Task ManualNonVirtualStaticValidatableBaseCompilesCleanlyWhenInherited()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Interfaces;
      using Beskar.Validation.Contracts.Models;

      namespace AuditGen;

      public class ManualBase : IStaticValidatable<ManualBase>
      {
         public static void Validate(in ManualBase instance, ref ValidationContext context)
         {
         }

         public void Validate(ref ValidationContext context)
         {
            var self = this;
            Validate(in self, ref context);
         }
      }

      [Validate]
      public sealed partial class DerivedFromManualDto : ManualBase
      {
         [Required]
         public string Name { get; set; } = string.Empty;
      }
      """;

      await AssertCompilesCleanly(src);
   }

   private static async Task AssertCompilesCleanly(string source)
   {
      var compilation = GeneratorTestHarness.CreateCompilation([source]);
      GeneratorTestHarness.RunGenerator(compilation, out var outputCompilation, out var genDiagnostics);

      await Assert.That(string.Join(" | ", genDiagnostics.Select(static d => d.ToString()))).IsEqualTo(string.Empty);

      var compileDiags = outputCompilation.GetDiagnostics();
      var errors = new List<Diagnostic>();

      for (var i = 0; i < compileDiags.Length; i++)
      {
         if (compileDiags[i].Severity == DiagnosticSeverity.Error)
         {
            errors.Add(compileDiags[i]);
         }
      }

      await Assert.That(string.Join(" | ", errors.Select(static e => e.ToString()))).IsEqualTo(string.Empty);
   }

   private static async Task AssertDiagnosticAndNoCompileErrors(string source, string expectedDiagnosticId)
   {
      var compilation = GeneratorTestHarness.CreateCompilation([source]);
      GeneratorTestHarness.RunGenerator(compilation, out var outputCompilation, out var genDiagnostics);

      var found = false;

      for (var i = 0; i < genDiagnostics.Length; i++)
      {
         if (genDiagnostics[i].Id == expectedDiagnosticId)
         {
            found = true;
            break;
         }
      }

      await Assert.That(found).IsTrue();

      var compileDiags = outputCompilation.GetDiagnostics();
      var errors = new List<Diagnostic>();

      for (var i = 0; i < compileDiags.Length; i++)
      {
         if (compileDiags[i].Severity == DiagnosticSeverity.Error)
         {
            errors.Add(compileDiags[i]);
         }
      }

      await Assert.That(string.Join(" | ", errors.Select(static e => e.ToString()))).IsEqualTo(string.Empty);
   }
}
