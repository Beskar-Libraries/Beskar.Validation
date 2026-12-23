using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator.Tests;

public sealed class GeneratorDiagnosticsTests
{
   [Test]
   public async Task EmitsBv0001WhenTypeIsNotPartial()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed class NotPartialDto { [Required] public string Name { get; set; } = ""; }
      """;

      await AssertDiagnostic(src, "BV0001");
   }

   [Test]
   public async Task EmitsBv0002WhenTypeIsStaticOrRefStruct()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public static partial class StaticDto { }
      """;

      await AssertDiagnostic(src, "BV0002");

      var refStructSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public ref partial struct RefDto { }
      """;

      await AssertDiagnostic(refStructSrc, "BV0002");
   }

   [Test]
   public async Task EmitsBv0003WhenRuleIsInapplicableToMemberType()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadRuleDto
      {
         [Email]
         public int NotAString { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0003");
   }

   [Test]
   public async Task EmitsBv0004WhenRangeOrLengthBoundsAreInvalid()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadBoundsDto
      {
         [Range(10, 5)]
         public int Value { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0004");
   }

   [Test]
   public async Task EmitsBv0005WhenCrossFieldTargetNotFound()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class MissingTargetDto
      {
         [EqualToProperty("DoesNotExist")]
         public string Confirm { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0005");
   }

   [Test]
   public async Task EmitsBv0006WhenConditionMemberIsInvalid()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadWhenDto
      {
         public int NotBool => 1;
         [Required(When = nameof(NotBool))]
         public string? Name { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0006");
   }

   [Test]
   public async Task EmitsBv0007WhenCustomRuleMethodSignatureInvalid()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      [CustomRule("MissingMethod")]
      public sealed partial class BadCustomDto
      {
         public string Name { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0007");
   }

   [Test]
   public async Task EmitsBv0008WhenParsableTargetDoesNotImplementISpanParsable()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadParsableDto
      {
         [Parsable(typeof(object))]
         public string Value { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0008");
   }

   [Test]
   public async Task EmitsBv0009WhenRegexPatternIsInvalid()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadRegexDto
      {
         [Pattern("[unclosed")]
         public string Value { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0009");
   }

   [Test]
   public async Task EmitsBv0010WhenUniqueItemsKeyPropertyMissing()
   {
      var src = """
      using System.Collections.Generic;
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      public sealed record Item(string Sku);
      [Validate]
      public sealed partial class BadUniqueDto
      {
         [UniqueItems(KeyProperty = "MissingProp")]
         public List<Item> Items { get; set; } = [];
      }
      """;

      await AssertDiagnostic(src, "BV0010");
   }

   [Test]
   public async Task EmitsBv0011WhenBoundLiteralCannotBeParsed()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadLiteralDto
      {
         [Range("not-a-decimal", "10.0")]
         public decimal Price { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0011");
   }

   [Test]
   public async Task EmitsBv0012WarningWhenNestedTypeIsNotValidatable()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      public sealed class PlainChild { public string X { get; set; } = ""; }
      [Validate]
      public sealed partial class BadNestedDto
      {
         [ValidateNested]
         public PlainChild? Child { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0012", DiagnosticSeverity.Warning);
   }

   [Test]
   public async Task EmitsBv0014WhenCrossFieldGroupHasTooFewOrMissingProperties()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      [MutuallyExclusive("OnlyOne")]
      public sealed partial class BadGroupDto
      {
         public string? OnlyOne { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0014");
   }

   [Test]
   public async Task EmitsBv0005WhenCrossFieldTypesAreIncompatible()
   {
      var orderingSrc = """
      using System;
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadCrossOrderDto
      {
         public int Count { get; set; }
         [GreaterThanProperty(nameof(Count))]
         public DateOnly StartDate { get; set; }
      }
      """;

      await AssertDiagnostic(orderingSrc, "BV0005");

      var eqSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadCrossEqDto
      {
         public int Count { get; set; }
         [EqualToProperty(nameof(Count))]
         public string Label { get; set; } = "";
      }
      """;

      await AssertDiagnostic(eqSrc, "BV0005");
   }

   [Test]
   public async Task EmitsBv0004WhenAllowedValuesConstantIncompatibleWithPropertyType()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadAllowedDto
      {
         [AllowedValues("not-a-number")]
         public int Count { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0004");
   }

   [Test]
   public async Task EmitsBv0011WhenByteBoundOverflowsByteRange()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadByteBoundDto
      {
         [Max(999)]
         public byte SmallVal { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0011");
   }

   [Test]
   public async Task EmitsBv0013WhenTypeIsFileLocal()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      file sealed partial class FileLocalDto
      {
         [Required]
         public string Name { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0013");
   }

   [Test]
   public async Task EmitsBv0004WhenMultipleOfStepIsZeroOrNegative()
   {
      var src = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadStepDto
      {
         [MultipleOf(-5)]
         public int Quantity { get; set; }
      }
      """;

      await AssertDiagnostic(src, "BV0004");
   }

   [Test]
   public async Task EmitsBv0009WhenNonBacktrackingCombinedWithIncompatibleRegexOptions()
   {
      var src = """
      using System.Text.RegularExpressions;
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadRegexFlagsDto
      {
         [Pattern("^abc$", Options = RegexOptions.NonBacktracking | RegexOptions.RightToLeft)]
         public string Code { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0009");
   }

   [Test]
   public async Task EmitsBv0004WhenItemValidTypeSafeIdGuidVersionIsOutOfRange()
   {
      var src = """
      using System;
      using System.Collections.Generic;
      using Beskar.Memory.Code.TypeIdGenerator.Attributes;
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [TypeSafeId]
      public readonly partial record struct ItemGuidId(Guid Value);
      [Validate]
      public sealed partial class BadItemGuidVersionDto
      {
         [ItemValidTypeSafeId(GuidVersion = 99)]
         public List<ItemGuidId> Ids { get; set; } = [];
      }
      """;

      await AssertDiagnostic(src, "BV0004");
   }

   [Test]
   public async Task EmitsBv0011WhenItemRangeOnNullableByteCollectionOverflows()
   {
      var src = """
      using System.Collections.Generic;
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      [Validate]
      public sealed partial class BadNullableByteRangeDto
      {
         [ItemRange(0, 999)]
         public List<byte?> Values { get; set; } = [];
      }
      """;

      await AssertDiagnostic(src, "BV0011");
   }

   [Test]
   public async Task EmitsBv0006AndBv0007WhenBaseConditionOrCustomRuleIsPrivate()
   {
      var condSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      public class PrivateCondBase
      {
         private bool SecretFlag => true;
      }
      [Validate]
      public sealed partial class DerivedPrivateCondDto : PrivateCondBase
      {
         [Required(When = "SecretFlag")]
         public string? Name { get; set; }
      }
      """;

      await AssertDiagnostic(condSrc, "BV0006");

      var customSrc = """
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      public class PrivateRuleBase
      {
         private bool CheckSecret() => true;
      }
      [Validate]
      [CustomRule("CheckSecret")]
      public sealed partial class DerivedPrivateRuleDto : PrivateRuleBase
      {
         public string Name { get; set; } = "";
      }
      """;

      await AssertDiagnostic(customSrc, "BV0007");
   }

   [Test]
   public async Task EmitsBv0008WhenParsableReferencesFileLocalType()
   {
      var src = """
      using System;
      using Beskar.Validation.Contracts.Attributes;
      namespace Diag;
      file readonly struct FileLocalParsable : ISpanParsable<FileLocalParsable>
      {
         public static FileLocalParsable Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => default;
         public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out FileLocalParsable result) { result = default; return true; }
         public static FileLocalParsable Parse(string s, IFormatProvider? provider) => default;
         public static bool TryParse(string? s, IFormatProvider? provider, out FileLocalParsable result) { result = default; return true; }
      }
      [Validate]
      public sealed partial class BadFileParsableDto
      {
         [Parsable(typeof(FileLocalParsable))]
         public string Raw { get; set; } = "";
      }
      """;

      await AssertDiagnostic(src, "BV0008");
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
