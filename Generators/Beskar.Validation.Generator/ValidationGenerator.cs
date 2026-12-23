using System.Collections.Immutable;
using System.Text;
using Beskar.Validation.Generator.Helpers.Diagnostics;
using Beskar.Validation.Generator.Helpers.Memory;
using Beskar.Validation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Beskar.Validation.Generator;

/// <summary>
/// Incremental Roslyn source generator emitting compile-time zero-allocation validators, DI registration helpers, and NativeAOT JSON converters.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed partial class ValidationGenerator : IIncrementalGenerator
{
   /// <summary>Name emitted in generated code headers.</summary>
   public const string GeneratorName = "Beskar.Validation.Generator";

   /// <summary>Version emitted in generated code headers.</summary>
   public const string GeneratorVersion = "11.0.0";

   /// <inheritdoc />
   public void Initialize(IncrementalGeneratorInitializationContext context)
   {
      var candidates = context.SyntaxProvider
         .ForAttributeWithMetadataName(
            fullyQualifiedMetadataName: ValidateAttributeMetadata,
            predicate: static (node, _) => node is TypeDeclarationSyntax,
            transform: static (ctx, ct) => TransformValidatedType(ctx, ct))
         .WithTrackingName("ValidatedTypeTransform");

      var perTypeModels = candidates
         .Where(static maybe => maybe.HasValue)
         .Select(static (maybe, _) => maybe.Value)
         .WithTrackingName("ValidatedTypeModel");

      var perTypeDiagnostics = candidates
         .Where(static maybe => maybe.Diagnostics.Length > 0)
         .Select(static (maybe, _) => maybe.Diagnostics)
         .WithTrackingName("ValidatedTypeDiagnostics");

      context.RegisterSourceOutput(perTypeModels, static (spc, spec) => RenderValidatedType(spc, in spec));
      context.RegisterSourceOutput(perTypeDiagnostics, static (spc, diagnostics) => RenderDiagnostics(spc, diagnostics));

      var registrations = perTypeModels
         .Select(static (spec, _) => new TypeRegistrationSpec(
            spec.FullTypeName,
            spec.IsPublic,
            spec.IsOpenGeneric,
            spec.RegisterInDi,
            spec.WrapperJsonTypes))
         .Collect()
         .WithTrackingName("TypeRegistrationList");

      var moduleInfo = context.CompilationProvider
         .Select(static (compilation, ct) => DiscoverModuleInfo(compilation, ct))
         .WithTrackingName("AssemblyModuleInfo");

      var assemblyModel = registrations
         .Combine(moduleInfo)
         .Select(static (pair, ct) => BuildAssemblyRegistration(pair.Left, pair.Right, ct))
         .WithTrackingName("AssemblyRegistrationModel");

      context.RegisterSourceOutput(assemblyModel, static (spc, spec) => RenderAssemblyRegistrations(spc, in spec));
   }

   private static AssemblyRegistrationSpec BuildAssemblyRegistration(
      ImmutableArray<TypeRegistrationSpec> items,
      AssemblyModuleInfoSpec moduleInfo,
      CancellationToken ct)
   {
      ct.ThrowIfCancellationRequested();

      if (items.IsDefaultOrEmpty)
      {
         return new AssemblyRegistrationSpec(
            moduleInfo,
            new SequenceArray<TypeRegistrationSpec>([]),
            new SequenceArray<WrapperJsonTypeSpec>([]));
      }

      var regList = new List<TypeRegistrationSpec>(items.Length);
      var seenTypes = new HashSet<string>(StringComparer.Ordinal);
      var wrapperMap = new Dictionary<(WrapperKindSpec, string), WrapperJsonTypeSpec>();

      for (var i = 0; i < items.Length; i++)
      {
         ct.ThrowIfCancellationRequested();
         var item = items[i];

         if (item.RegisterInDi && !item.IsOpenGeneric && seenTypes.Add(item.FullTypeName))
         {
            regList.Add(item);
         }

         var wrappers = item.WrapperJsonTypes.Array;

         for (var j = 0; j < wrappers.Length; j++)
         {
            var w = wrappers[j];
            var key = (w.WrapperKind, w.InnerFullTypeName);

            if (!wrapperMap.TryGetValue(key, out var existing))
            {
               wrapperMap[key] = w;
            }
            else if (w.IsPublic && !existing.IsPublic)
            {
               wrapperMap[key] = w;
            }
         }
      }

      regList.Sort(static (a, b) => string.CompareOrdinal(a.FullTypeName, b.FullTypeName));

      var uniqueWrappers = new List<WrapperJsonTypeSpec>(wrapperMap.Count);

      foreach (var pair in wrapperMap)
      {
         uniqueWrappers.Add(pair.Value);
      }

      uniqueWrappers.Sort(static (a, b) =>
      {
         var cmp = a.WrapperKind.CompareTo(b.WrapperKind);
         return cmp != 0 ? cmp : string.CompareOrdinal(a.InnerFullTypeName, b.InnerFullTypeName);
      });

      return new AssemblyRegistrationSpec(
         moduleInfo,
         new SequenceArray<TypeRegistrationSpec>(regList.ToArray()),
         new SequenceArray<WrapperJsonTypeSpec>(uniqueWrappers.ToArray()));
   }

   internal static string EscapeIdentifier(string identifier)
   {
      if (string.IsNullOrEmpty(identifier))
      {
         return identifier;
      }

      return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None
         ? "@" + identifier
         : identifier;
   }

   internal static string EscapeString(string value)
   {
      if (string.IsNullOrEmpty(value))
      {
         return value;
      }

      var needsEscape = false;

      for (var i = 0; i < value.Length; i++)
      {
         if (NeedsEscape(value[i]))
         {
            needsEscape = true;
            break;
         }
      }

      if (!needsEscape)
      {
         return value;
      }

      var sb = new StringBuilder(value.Length + 8);

      for (var i = 0; i < value.Length; i++)
      {
         var ch = value[i];

         switch (ch)
         {
            case '\\':
               sb.Append("\\\\");
               break;
            case '"':
               sb.Append("\\\"");
               break;
            case '\0':
               sb.Append("\\0");
               break;
            case '\r':
               sb.Append("\\r");
               break;
            case '\n':
               sb.Append("\\n");
               break;
            case '\t':
               sb.Append("\\t");
               break;
            case '\u0085':
               sb.Append("\\u0085");
               break;
            case '\u2028':
               sb.Append("\\u2028");
               break;
            case '\u2029':
               sb.Append("\\u2029");
               break;
            default:
               sb.Append(ch);
               break;
         }
      }

      return sb.ToString();
   }

   private static bool NeedsEscape(char ch)
      => ch is '\\' or '"' or '\0' or '\r' or '\n' or '\t' or '\u0085' or '\u2028' or '\u2029';
}
