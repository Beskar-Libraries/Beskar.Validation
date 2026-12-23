using Beskar.Validation.Generator.Helpers.Diagnostics;
using Beskar.Validation.Generator.Helpers.Memory;
using Beskar.Validation.Generator.Models;
using Beskar.Validation.Generator.Rendering;
using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator;

public sealed partial class ValidationGenerator
{
   private static void RenderValidatedType(SourceProductionContext spc, in ValidatedTypeSpec spec)
   {
      var renderer = new TypeValidatorRenderer(spc)
      {
         Spec = spec
      };

      renderer.Render(spec.HintName + ".Validation.g.cs");
   }

   private static void RenderAssemblyRegistrations(SourceProductionContext spc, in AssemblyRegistrationSpec spec)
   {
      if (spec.Registrations.Length == 0 && spec.UniqueJsonWrappers.Length == 0)
      {
         return;
      }

      var renderer = new AssemblyRegistrationRenderer(spc)
      {
         Spec = spec
      };

      renderer.Render(spec.ModuleInfo.ModuleName + "ValidationRegistrations.g.cs");
   }

   private static void RenderDiagnostics(SourceProductionContext spc, SequenceArray<DiagnosticSpec> diagnostics)
   {
      spc.DispatchDiagnostics(DiagnosticDescriptors, diagnostics);
   }
}
