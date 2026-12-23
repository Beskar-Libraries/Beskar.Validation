using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator.Tests;

public sealed class GeneratorStrictModesTests
{
   [Test]
   public async Task GeneratedCodeCompilesCleanlyWithNullableDisabledAndNoImplicitUsingsAndObsolete()
   {
      var src = """
      namespace StrictConsumer;

      [System.Obsolete("Legacy model")]
      [Beskar.Validation.Contracts.Attributes.Validate]
      public sealed partial class LegacyDto
      {
         [System.Obsolete("Legacy prop")]
         [Beskar.Validation.Contracts.Attributes.Required]
         [Beskar.Validation.Contracts.Attributes.Parsable(typeof(char))]
         [Beskar.Validation.Contracts.Attributes.Parsable(typeof(System.Net.IPAddress))]
         public string RawValue { get; set; }

         [Beskar.Validation.Contracts.Attributes.Range(1, 100)]
         public Beskar.Validation.Contracts.Models.Patch<int> Count { get; set; }
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([src], nullable: NullableContextOptions.Disable);
      GeneratorTestHarness.RunGenerator(compilation, out var outputCompilation, out var genDiagnostics);

      await Assert.That(genDiagnostics.Length).IsEqualTo(0);

      var compileDiags = outputCompilation.GetDiagnostics();
      var errors = new List<Diagnostic>();

      for (var i = 0; i < compileDiags.Length; i++)
      {
         if (compileDiags[i].Severity == DiagnosticSeverity.Error)
         {
            errors.Add(compileDiags[i]);
         }
      }

      var errorText = string.Join(" | ", errors.Select(static e => e.ToString()));
      await Assert.That(errorText).IsEqualTo(string.Empty);
   }

   [Test]
   public async Task MultiAssemblyWithInternalsVisibleToCompilesWithZeroAmbiguity()
   {
      var moduleSource = """
      using System.Runtime.CompilerServices;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Models;

      [assembly: InternalsVisibleTo("HostAssembly")]
      [assembly: ValidationModule("Orders")]

      namespace OrdersModule;

      [Validate]
      public sealed partial record OrderDto([Required] string Sku, Patch<int> Qty);
      """;

      var moduleComp = GeneratorTestHarness.CreateCompilation([moduleSource], assemblyName: "OrdersModule");
      GeneratorTestHarness.RunGenerator(moduleComp, out var updatedModuleComp, out var modGenDiags);

      await Assert.That(modGenDiags.Length).IsEqualTo(0);

      using var ms = new MemoryStream();
      var emitResult = updatedModuleComp.Emit(ms);
      await Assert.That(emitResult.Success).IsTrue();

      var moduleRef = MetadataReference.CreateFromImage(ms.ToArray());

      var hostSource = """
      using System.Text.Json;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Models;
      using Beskar.Validation.DependencyInjection;
      using Beskar.Validation.Generated;
      using Microsoft.Extensions.DependencyInjection;

      namespace HostApp;

      [Validate]
      public sealed partial record HostDto([Required] string Name, Patch<string> Tag);

      public static class Startup
      {
         public static void Configure(IServiceCollection services)
         {
            services.AddBeskarValidation()
               .AddOrdersValidators()
               .AddGeneratedValidators();

            var json = new JsonSerializerOptions();
            json.AddOrdersValidationJsonConverters();
            json.AddGeneratedValidationJsonConverters();
         }
      }
      """;

      var hostComp = GeneratorTestHarness.CreateCompilation([hostSource], assemblyName: "HostAssembly", extraReferences: [moduleRef]);
      GeneratorTestHarness.RunGenerator(hostComp, out var updatedHostComp, out var hostGenDiags);

      await Assert.That(hostGenDiags.Length).IsEqualTo(0);

      var hostDiags = updatedHostComp.GetDiagnostics();
      var hostErrors = new List<Diagnostic>();

      for (var i = 0; i < hostDiags.Length; i++)
      {
         if (hostDiags[i].Severity == DiagnosticSeverity.Error)
         {
            hostErrors.Add(hostDiags[i]);
         }
      }

      var hostErrorText = string.Join(" | ", hostErrors.Select(static e => e.ToString()));
      await Assert.That(hostErrorText).IsEqualTo(string.Empty);
   }

   [Test]
   public async Task ComplexMatrixWithGenericContainerDecimalAllowedValuesAndNullableUniqueKeyCompilesCleanly()
   {
      var src = """
      using System;
      using System.Collections.Generic;
      using System.Collections.Immutable;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.Contracts.Models;

      namespace MatrixConsumer;

      public sealed record LineDto(string Sku);

      public sealed partial class GenericEnvelope<T>
      {
         [Validate]
         public sealed partial class NestedPayload
         {
            [Required]
            public string Name { get; init; } = "";

            [AllowedValues(1, 2, 5)]
            public decimal Tier { get; init; }

            [AllowedValues(10, 20)]
            public Half Ratio { get; init; }

            [UniqueItems(KeyProperty = nameof(LineDto.Sku), IgnoreCase = true)]
            public List<LineDto?> NullableLines { get; init; } = [];

            [UniqueItems(KeyProperty = nameof(LineDto.Sku))]
            public ReadOnlyMemory<LineDto> MemoryLines { get; init; }

            [MinLength(1)]
            public ImmutableArray<string> Tags { get; init; } = ["ok"];

            public DateOnly? OtherDate { get; init; }

            [EqualToProperty(nameof(OtherDate))]
            public DateOnly PrimaryDate { get; init; }
         }
      }
      """;

      var compilation = GeneratorTestHarness.CreateCompilation([src]);
      GeneratorTestHarness.RunGenerator(compilation, out var outputCompilation, out var genDiagnostics);

      await Assert.That(genDiagnostics.Length).IsEqualTo(0);

      var compileDiags = outputCompilation.GetDiagnostics();
      var badDiags = new List<Diagnostic>();

      for (var i = 0; i < compileDiags.Length; i++)
      {
         if (compileDiags[i].Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
         {
            badDiags.Add(compileDiags[i]);
         }
      }

      var diagText = string.Join(" | ", badDiags.Select(static e => e.ToString()));
      await Assert.That(diagText).IsEqualTo(string.Empty);
   }

   [Test]
   public async Task InternalsVisibleToModuleRetainsModuleScopedInternalExtension()
   {
      var moduleSource = """
      using System.Runtime.CompilerServices;
      using Beskar.Validation.Contracts.Attributes;
      using Beskar.Validation.DependencyInjection;
      using Beskar.Validation.Generated.OrdersInternal;
      using Microsoft.Extensions.DependencyInjection;

      [assembly: InternalsVisibleTo("SomeFriendTestAssembly")]
      [assembly: ValidationModule("OrdersInternal")]

      namespace OrdersInternal;

      [Validate]
      internal sealed partial record InternalOrderDto([Required] string Sku);

      internal static class InternalSetup
      {
         internal static void Register(IServiceCollection services)
            => services.AddBeskarValidation().AddGeneratedValidators();
      }
      """;

      var comp = GeneratorTestHarness.CreateCompilation([moduleSource], assemblyName: "OrdersInternal");
      GeneratorTestHarness.RunGenerator(comp, out var updatedComp, out var genDiags);

      await Assert.That(genDiags.Length).IsEqualTo(0);

      var diags = updatedComp.GetDiagnostics();
      var errors = new List<Diagnostic>();

      for (var i = 0; i < diags.Length; i++)
      {
         if (diags[i].Severity == DiagnosticSeverity.Error)
         {
            errors.Add(diags[i]);
         }
      }

      var errorText = string.Join(" | ", errors.Select(static e => e.ToString()));
      await Assert.That(errorText).IsEqualTo(string.Empty);
   }
}
