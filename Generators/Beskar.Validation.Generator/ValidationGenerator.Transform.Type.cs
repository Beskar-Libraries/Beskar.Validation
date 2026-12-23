using System.Globalization;
using System.Text;
using Beskar.Validation.Generator.Helpers.Diagnostics;
using Beskar.Validation.Generator.Helpers.Memory;
using Beskar.Validation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Beskar.Validation.Generator;

public sealed partial class ValidationGenerator
{
   private static readonly SymbolDisplayFormat FullyQualifiedFormat = new(
      globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
      typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
      genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
      miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers | SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

   private static AssemblyModuleInfoSpec DiscoverModuleInfo(Compilation compilation, CancellationToken ct)
   {
      ct.ThrowIfCancellationRequested();

      string? customModule = null;
      var exposesInternals = false;
      var attrs = compilation.Assembly.GetAttributes();

      for (var i = 0; i < attrs.Length; i++)
      {
         if (HasMetadataName(attrs[i].AttributeClass, ValidationModuleAttributeMetadata)
            && attrs[i].ConstructorArguments.Length > 0
            && attrs[i].ConstructorArguments[0].Value is string rawName
            && !string.IsNullOrWhiteSpace(rawName))
         {
            customModule = SanitizeIdentifier(rawName);
         }
         else if (HasMetadataName(attrs[i].AttributeClass, "System.Runtime.CompilerServices.InternalsVisibleToAttribute"))
         {
            exposesInternals = true;
         }
      }

      var rawAssemblyName = compilation.AssemblyName ?? "Generated";
      var assemblyPrefix = SanitizeIdentifier(rawAssemblyName);
      var moduleName = string.IsNullOrEmpty(customModule) ? assemblyPrefix : customModule!;
      var depth = ComputeValidationDependencyDepth(compilation);

      return new AssemblyModuleInfoSpec(moduleName, assemblyPrefix, depth, exposesInternals);
   }

   private static int ComputeValidationDependencyDepth(Compilation compilation)
   {
      var depth = 1;

      foreach (var referenced in compilation.SourceModule.ReferencedAssemblySymbols)
      {
         var refs = referenced.Modules;
         var usesValidation = false;

         foreach (var module in refs)
         {
            foreach (var sub in module.ReferencedAssemblies)
            {
               if (string.Equals(sub.Name, "Beskar.Validation", StringComparison.Ordinal)
                  || string.Equals(sub.Name, "Beskar.Validation.Contracts", StringComparison.Ordinal))
               {
                  usesValidation = true;
                  break;
               }
            }

            if (usesValidation)
            {
               break;
            }
         }

         if (usesValidation)
         {
            depth++;
         }
      }

      return depth;
   }

   private static MaybeSpec<ValidatedTypeSpec> TransformValidatedType(
      GeneratorAttributeSyntaxContext ctx,
      CancellationToken ct)
   {
      ct.ThrowIfCancellationRequested();

      if (ctx.TargetSymbol is not INamedTypeSymbol typeSymbol)
      {
         return DiagnosticBuilder<ValidatedTypeSpec>.CreateEmpty();
      }

      var location = ctx.TargetNode.GetLocation();
      using var diagnostics = DiagnosticBuilder<ValidatedTypeSpec>.Create();

      if (typeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct)
         || typeSymbol.IsStatic
         || typeSymbol.IsRefLikeType)
      {
         diagnostics.Add(DiagnosticIdUnsupportedTypeKind, location, typeSymbol.Name);
         return diagnostics.Build();
      }

      if (HasErrorOrInaccessibleContainingTypes(typeSymbol))
      {
         diagnostics.Add(DiagnosticIdInaccessibleOrErrorType, location, typeSymbol.ToDisplayString());
         return diagnostics.Build();
      }

      if (!IsPartialChain(ctx.TargetNode, typeSymbol))
      {
         diagnostics.Add(DiagnosticIdMustBePartial, location, typeSymbol.Name);
         return diagnostics.Build();
      }

      var validateAttr = ctx.Attributes.Length > 0
         ? ctx.Attributes[0]
         : FindAttribute(typeSymbol, ValidateAttributeMetadata);

      if (validateAttr is null)
      {
         return DiagnosticBuilder<ValidatedTypeSpec>.CreateEmpty();
      }

      byte defaultFailureMode = 0;
      var hasExplicitDefaultFailureMode = false;
      var autoValidateNested = true;
      var registerInDi = true;
      var useJsonPropertyNames = false;

      for (var i = 0; i < validateAttr.NamedArguments.Length; i++)
      {
         var arg = validateAttr.NamedArguments[i];

         if (string.Equals(arg.Key, "DefaultFailureMode", StringComparison.Ordinal) && arg.Value.Value is byte fm)
         {
            defaultFailureMode = fm;
            hasExplicitDefaultFailureMode = true;
         }
         else if (string.Equals(arg.Key, "AutoValidateNested", StringComparison.Ordinal) && arg.Value.Value is bool avn)
         {
            autoValidateNested = avn;
         }
         else if (string.Equals(arg.Key, "RegisterInDi", StringComparison.Ordinal) && arg.Value.Value is bool rdi)
         {
            registerInDi = rdi;
         }
         else if (string.Equals(arg.Key, "UseJsonPropertyNames", StringComparison.Ordinal) && arg.Value.Value is bool jpn)
         {
            useJsonPropertyNames = jpn;
         }
      }

      var containingTypes = BuildContainingTypes(typeSymbol);
      var typeKind = ResolveTypeKind(typeSymbol);
      var typeParams = FormatTypeParameters(typeSymbol);
      var fullTypeName = typeSymbol.ToDisplayString(FullyQualifiedFormat);
      var isPublic = IsEffectivelyPublic(typeSymbol);
      var isAccessibleInternal = IsEffectivelyAccessibleInternal(typeSymbol, typeSymbol.ContainingAssembly);
      var isOpenGeneric = typeSymbol.IsGenericType || ContainsTypeParameter(typeSymbol);
      var ns = typeSymbol.ContainingNamespace is { IsGlobalNamespace: false } cns
         ? EscapeNamespace(cns)
         : null;

      var hasValidatedBase = false;
      var baseHasOverridableValidate = false;
      var baseDeclaresInstanceValidate = false;
      INamedTypeSymbol? validatedBaseSymbol = null;
      string? validatedBaseFullName = null;

      if (typeSymbol.TypeKind == TypeKind.Class && typeSymbol.BaseType is { SpecialType: SpecialType.None } baseType)
      {
         var current = baseType;

         while (current is not null && current.SpecialType == SpecialType.None)
         {
            var baseHasValidateAttr = HasAttribute(current, ValidateAttributeMetadata);

            if (baseHasValidateAttr || ImplementsInterface(current, InterfacesNs + "IStaticValidatable`1"))
            {
               hasValidatedBase = true;
               validatedBaseSymbol = current;
               validatedBaseFullName = current.ToDisplayString(FullyQualifiedFormat);
               InspectBaseInstanceValidate(current, baseHasValidateAttr, out baseHasOverridableValidate, out baseDeclaresInstanceValidate);
               break;
            }

            current = current.BaseType;
         }
      }

      var baseHandlesCustom = validatedBaseSymbol is not null && ImplementsInterface(validatedBaseSymbol, CustomValidatableMetadata);
      var implementsCustom = !baseHandlesCustom && ImplementsInterface(typeSymbol, CustomValidatableMetadata);
      var primaryCtorParams = CollectPrimaryConstructorParams(typeSymbol);
      var candidateSymbols = CollectCandidateMembers(typeSymbol, hasValidatedBase);
      var memberLookup = BuildMemberLookup(typeSymbol);
      var requiredUsings = new HashSet<string>(StringComparer.Ordinal);
      var wrapperJsonTypes = new List<WrapperJsonTypeSpec>();
      var members = new List<ValidatedMemberSpec>(candidateSymbols.Count);

      for (var i = 0; i < candidateSymbols.Count; i++)
      {
         ct.ThrowIfCancellationRequested();
         var memberSym = candidateSymbols[i];

         var memberSpec = AnalyzeMember(
            typeSymbol,
            memberSym,
            primaryCtorParams,
            memberLookup,
            autoValidateNested,
            useJsonPropertyNames,
            isOpenGeneric,
            requiredUsings,
            wrapperJsonTypes,
            diagnostics,
            ct);

         if (memberSpec.HasValue)
         {
            members.Add(memberSpec.Value);
         }
      }

      var crossFieldGroups = AnalyzeCrossFieldGroups(typeSymbol, primaryCtorParams, memberLookup, useJsonPropertyNames, diagnostics, ct);
      var typeCustomRules = AnalyzeTypeCustomRules(typeSymbol, diagnostics, ct);

      var sortedUsings = new List<string>(requiredUsings);
      sortedUsings.Sort(StringComparer.Ordinal);

      var spec = new ValidatedTypeSpec(
         HintName: BuildHintName(typeSymbol),
         Namespace: ns,
         Accessibility: AccessibilityToKeyword(typeSymbol.DeclaredAccessibility),
         TypeName: typeSymbol.Name,
         TypeParameters: typeParams,
         FullTypeName: fullTypeName,
         TypeKind: typeKind,
         IsSealed: typeSymbol.IsSealed || typeSymbol.TypeKind == TypeKind.Struct,
         IsAbstract: typeSymbol.IsAbstract,
         IsPublic: isPublic,
         IsOpenGeneric: isOpenGeneric,
         RegisterInDi: registerInDi && isAccessibleInternal,
         ImplementsCustomValidatable: implementsCustom,
         HasValidatedBaseType: hasValidatedBase,
         BaseHasOverridableValidate: baseHasOverridableValidate,
         BaseDeclaresInstanceValidate: baseDeclaresInstanceValidate,
         ValidatedBaseFullTypeName: validatedBaseFullName,
         DefaultFailureMode: defaultFailureMode,
         HasExplicitDefaultFailureMode: hasExplicitDefaultFailureMode,
         ContainingTypes: new SequenceArray<ContainingTypeSpec>(containingTypes),
         RequiredUsingNamespaces: new SequenceArray<string>(sortedUsings.ToArray()),
         Members: new SequenceArray<ValidatedMemberSpec>(members.ToArray()),
         CrossFieldGroups: new SequenceArray<CrossFieldGroupSpec>(crossFieldGroups),
         TypeCustomRules: new SequenceArray<CustomRuleMethodSpec>(typeCustomRules),
         WrapperJsonTypes: new SequenceArray<WrapperJsonTypeSpec>(wrapperJsonTypes.ToArray()));

      return diagnostics.Build(spec);
   }

   private static bool IsPartialChain(SyntaxNode targetNode, INamedTypeSymbol typeSymbol)
   {
      if (targetNode is not TypeDeclarationSyntax typeDecl || !HasPartialModifier(typeDecl))
      {
         return false;
      }

      var parentSyntax = targetNode.Parent;

      while (parentSyntax is TypeDeclarationSyntax parentTypeDecl)
      {
         if (!HasPartialModifier(parentTypeDecl))
         {
            return false;
         }

         parentSyntax = parentTypeDecl.Parent;
      }

      var container = typeSymbol.ContainingType;

      while (container is not null)
      {
         var anyPartial = false;

         for (var i = 0; i < container.DeclaringSyntaxReferences.Length; i++)
         {
            if (container.DeclaringSyntaxReferences[i].GetSyntax() is TypeDeclarationSyntax decl && HasPartialModifier(decl))
            {
               anyPartial = true;
               break;
            }
         }

         if (!anyPartial)
         {
            return false;
         }

         container = container.ContainingType;
      }

      return true;
   }

   private static bool HasPartialModifier(TypeDeclarationSyntax decl)
   {
      for (var i = 0; i < decl.Modifiers.Count; i++)
      {
         if (decl.Modifiers[i].IsKind(SyntaxKind.PartialKeyword))
         {
            return true;
         }
      }

      return false;
   }

   private static bool HasErrorOrInaccessibleContainingTypes(INamedTypeSymbol symbol)
   {
      if (symbol.TypeKind == TypeKind.Error)
      {
         return true;
      }

      var current = symbol;

      while (current is not null)
      {
         if (current.TypeKind == TypeKind.Error || current.IsFileLocal)
         {
            return true;
         }

         for (var i = 0; i < current.TypeArguments.Length; i++)
         {
            if (current.TypeArguments[i].TypeKind == TypeKind.Error)
            {
               return true;
            }
         }

         current = current.ContainingType;
      }

      return false;
   }

   private static bool IsEffectivelyPublic(ITypeSymbol symbol)
   {
      if (symbol is IArrayTypeSymbol arr)
      {
         return IsEffectivelyPublic(arr.ElementType);
      }

      if (symbol is INamedTypeSymbol named)
      {
         var current = named;

         while (current is not null)
         {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
               return false;
            }

            for (var i = 0; i < current.TypeArguments.Length; i++)
            {
               if (!IsEffectivelyPublic(current.TypeArguments[i]))
               {
                  return false;
               }
            }

            current = current.ContainingType;
         }

         return true;
      }

      return symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.NotApplicable;
   }

   private static bool IsEffectivelyAccessibleInternal(ITypeSymbol symbol, IAssemblySymbol currentAssembly)
   {
      if (symbol is IArrayTypeSymbol arr)
      {
         return IsEffectivelyAccessibleInternal(arr.ElementType, currentAssembly);
      }

      if (symbol is INamedTypeSymbol named)
      {
         var current = named;

         while (current is not null)
         {
            if (current.TypeKind == TypeKind.Error || current.IsFileLocal)
            {
               return false;
            }

            var accessible = current.DeclaredAccessibility switch
            {
               Accessibility.Public => true,
               Accessibility.Internal or Accessibility.ProtectedOrInternal =>
                  SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, currentAssembly)
                  || current.ContainingAssembly.GivesAccessTo(currentAssembly),
               _ => false
            };

            if (!accessible)
            {
               return false;
            }

            for (var i = 0; i < current.TypeArguments.Length; i++)
            {
               if (!IsEffectivelyAccessibleInternal(current.TypeArguments[i], currentAssembly))
               {
                  return false;
               }
            }

            current = current.ContainingType;
         }

         return true;
      }

      return symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.NotApplicable;
   }

   private static void InspectBaseInstanceValidate(
      INamedTypeSymbol baseSymbol,
      bool baseHasValidateAttr,
      out bool hasOverridableValidate,
      out bool declaresInstanceValidate)
   {
      if (baseHasValidateAttr && !baseSymbol.IsSealed)
      {
         hasOverridableValidate = true;
         declaresInstanceValidate = true;
         return;
      }

      var current = baseSymbol;

      while (current is not null && current.SpecialType == SpecialType.None)
      {
         var members = current.GetMembers("Validate");

         for (var i = 0; i < members.Length; i++)
         {
            if (members[i] is IMethodSymbol { IsStatic: false, ReturnsVoid: true, Parameters.Length: 1 } method
               && method.ExplicitInterfaceImplementations.Length == 0
               && method.Parameters[0].RefKind == RefKind.Ref
               && method.Parameters[0].Type is INamedTypeSymbol paramType
               && HasMetadataName(paramType, ValidationContextMetadata))
            {
               declaresInstanceValidate = true;
               hasOverridableValidate = (method.IsVirtual || method.IsOverride || method.IsAbstract) && !method.IsSealed;
               return;
            }
         }

         current = current.BaseType;
      }

      declaresInstanceValidate = false;
      hasOverridableValidate = false;
   }

   private static string EscapeNamespace(INamespaceSymbol ns)
   {
      var parts = new Stack<string>();
      var current = ns;

      while (current is not null && !current.IsGlobalNamespace)
      {
         parts.Push(EscapeIdentifier(current.Name));
         current = current.ContainingNamespace;
      }

      return string.Join(".", parts);
   }

   private static ContainingTypeSpec[] BuildContainingTypes(INamedTypeSymbol typeSymbol)
   {
      if (typeSymbol.ContainingType is null)
      {
         return [];
      }

      var list = new List<ContainingTypeSpec>(2);
      var current = typeSymbol.ContainingType;

      while (current is not null)
      {
         list.Add(new ContainingTypeSpec(
            ResolveTypeKind(current),
            AccessibilityToKeyword(current.DeclaredAccessibility),
            current.Name,
            FormatTypeParameters(current)));

         current = current.ContainingType;
      }

      list.Reverse();
      return list.ToArray();
   }

   private static TypeKindSpec ResolveTypeKind(INamedTypeSymbol symbol)
   {
      if (symbol.IsRecord)
      {
         if (symbol.TypeKind == TypeKind.Struct)
         {
            return symbol.IsReadOnly ? TypeKindSpec.ReadOnlyRecordStruct : TypeKindSpec.RecordStruct;
         }

         return TypeKindSpec.RecordClass;
      }

      if (symbol.TypeKind == TypeKind.Struct)
      {
         return symbol.IsReadOnly ? TypeKindSpec.ReadOnlyStruct : TypeKindSpec.Struct;
      }

      return TypeKindSpec.Class;
   }

   private static string FormatTypeParameters(INamedTypeSymbol symbol)
   {
      if (!symbol.IsGenericType || symbol.TypeParameters.Length == 0)
      {
         return string.Empty;
      }

      var sb = new StringBuilder();
      sb.Append('<');

      for (var i = 0; i < symbol.TypeParameters.Length; i++)
      {
         if (i > 0)
         {
            sb.Append(", ");
         }

         sb.Append(EscapeIdentifier(symbol.TypeParameters[i].Name));
      }

      sb.Append('>');
      return sb.ToString();
   }

   private static string AccessibilityToKeyword(Accessibility accessibility)
      => accessibility switch
      {
         Accessibility.Public => "public",
         Accessibility.Internal => "internal",
         Accessibility.Protected => "protected",
         Accessibility.ProtectedOrInternal => "protected internal",
         Accessibility.ProtectedAndInternal => "private protected",
         Accessibility.Private => "private",
         _ => "internal"
      };

   private static string BuildHintName(INamedTypeSymbol symbol)
   {
      var sb = new StringBuilder(64);

      if (symbol.ContainingNamespace is { IsGlobalNamespace: false } ns)
      {
         var nsParts = new Stack<string>();
         var curNs = ns;

         while (curNs is not null && !curNs.IsGlobalNamespace)
         {
            nsParts.Push(curNs.Name);
            curNs = curNs.ContainingNamespace;
         }

         while (nsParts.Count > 0)
         {
            sb.Append(nsParts.Pop());
            sb.Append('.');
         }
      }

      var stack = new Stack<INamedTypeSymbol>();
      var current = symbol;

      while (current is not null)
      {
         stack.Push(current);
         current = current.ContainingType;
      }

      var first = true;

      while (stack.Count > 0)
      {
         var item = stack.Pop();

         if (!first)
         {
            sb.Append('.');
         }

         first = false;
         sb.Append(item.Name);

         if (item.TypeParameters.Length > 0)
         {
            sb.Append('-');
            sb.Append(item.TypeParameters.Length.ToString(CultureInfo.InvariantCulture));
         }
      }

      return sb.ToString();
   }

   private static Dictionary<string, IParameterSymbol> CollectPrimaryConstructorParams(INamedTypeSymbol typeSymbol)
   {
      var map = new Dictionary<string, IParameterSymbol>(StringComparer.Ordinal);
      var ctors = typeSymbol.InstanceConstructors;

      for (var i = 0; i < ctors.Length; i++)
      {
         var ctor = ctors[i];

         if (ctor.Parameters.Length == 0)
         {
            continue;
         }

         var isPrimary = false;

         for (var j = 0; j < ctor.DeclaringSyntaxReferences.Length; j++)
         {
            if (ctor.DeclaringSyntaxReferences[j].GetSyntax() is TypeDeclarationSyntax)
            {
               isPrimary = true;
               break;
            }
         }

         if (!isPrimary)
         {
            continue;
         }

         for (var p = 0; p < ctor.Parameters.Length; p++)
         {
            var param = ctor.Parameters[p];

            if (!map.ContainsKey(param.Name))
            {
               map[param.Name] = param;
            }
         }

         break;
      }

      return map;
   }

   private static List<ISymbol> CollectCandidateMembers(INamedTypeSymbol typeSymbol, bool stopAtValidatedBase)
   {
      var list = new List<ISymbol>();
      var indexByName = new Dictionary<string, int>(StringComparer.Ordinal);
      var types = new List<INamedTypeSymbol> { typeSymbol };

      if (typeSymbol.TypeKind == TypeKind.Class)
      {
         var current = typeSymbol.BaseType;

         while (current is not null && current.SpecialType == SpecialType.None)
         {
            if (stopAtValidatedBase
               && (HasAttribute(current, ValidateAttributeMetadata) || ImplementsInterface(current, InterfacesNs + "IStaticValidatable`1")))
            {
               break;
            }

            types.Add(current);
            current = current.BaseType;
         }
      }

      for (var t = types.Count - 1; t >= 0; t--)
      {
         var members = types[t].GetMembers();

         for (var i = 0; i < members.Length; i++)
         {
            var member = members[i];

            if (member.IsStatic || member.IsImplicitlyDeclared)
            {
               continue;
            }

            if (member is IPropertySymbol prop)
            {
               if (prop.IsIndexer
                  || prop.GetMethod is null
                  || prop.IsWriteOnly
                  || prop.ExplicitInterfaceImplementations.Length > 0
                  || prop.Name == "EqualityContract"
                  || !IsMemberAccessibleFrom(prop, typeSymbol)
                  || !IsMemberAccessibleFrom(prop.GetMethod, typeSymbol))
               {
                  continue;
               }

               if (indexByName.TryGetValue(prop.Name, out var existingIdx))
               {
                  list[existingIdx] = prop;
               }
               else
               {
                  indexByName[prop.Name] = list.Count;
                  list.Add(prop);
               }
            }
            else if (member is IFieldSymbol field)
            {
               if (field.IsConst
                  || field.AssociatedSymbol is not null
                  || !IsMemberAccessibleFrom(field, typeSymbol))
               {
                  continue;
               }

               if (indexByName.TryGetValue(field.Name, out var existingIdx))
               {
                  list[existingIdx] = field;
               }
               else
               {
                  indexByName[field.Name] = list.Count;
                  list.Add(field);
               }
            }
         }
      }

      return list;
   }

   private static Dictionary<string, ISymbol> BuildMemberLookup(INamedTypeSymbol typeSymbol)
   {
      var map = new Dictionary<string, ISymbol>(StringComparer.Ordinal);
      var current = typeSymbol;

      while (current is not null && current.SpecialType == SpecialType.None)
      {
         var members = current.GetMembers();

         for (var i = 0; i < members.Length; i++)
         {
            var member = members[i];

            if (member.IsStatic || member.IsImplicitlyDeclared)
            {
               continue;
            }

            if (member is IPropertySymbol { IsIndexer: false, GetMethod: not null, ExplicitInterfaceImplementations.Length: 0 } prop)
            {
               if (!IsMemberAccessibleFrom(prop, typeSymbol) || !IsMemberAccessibleFrom(prop.GetMethod, typeSymbol))
               {
                  continue;
               }

               if (!map.ContainsKey(prop.Name))
               {
                  map[prop.Name] = prop;
               }
            }
            else if (member is IFieldSymbol { AssociatedSymbol: null } field)
            {
               if (!IsMemberAccessibleFrom(field, typeSymbol))
               {
                  continue;
               }

               if (!map.ContainsKey(field.Name))
               {
                  map[field.Name] = field;
               }
            }
         }

         current = current.BaseType;
      }

      return map;
   }

   private static bool IsMemberAccessibleFrom(ISymbol member, INamedTypeSymbol accessingType)
   {
      if (SymbolEqualityComparer.Default.Equals(member.ContainingType, accessingType))
      {
         return true;
      }

      var sameAssembly = SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, accessingType.ContainingAssembly);

      return member.DeclaredAccessibility switch
      {
         Accessibility.Public => true,
         Accessibility.Protected => true,
         Accessibility.ProtectedOrInternal => true,
         Accessibility.Internal => sameAssembly,
         Accessibility.ProtectedAndInternal => sameAssembly,
         _ => false
      };
   }

   private static bool ImplementsInterface(ITypeSymbol type, string interfaceMetadataName)
   {
      if (type is INamedTypeSymbol named && HasMetadataName(named.OriginalDefinition, interfaceMetadataName))
      {
         return true;
      }

      var ifaces = type.AllInterfaces;

      for (var i = 0; i < ifaces.Length; i++)
      {
         if (HasMetadataName(ifaces[i].OriginalDefinition, interfaceMetadataName))
         {
            return true;
         }
      }

      return false;
   }

   private static bool IsValidatableType(ITypeSymbol type)
      => HasAttribute(type, ValidateAttributeMetadata) || ImplementsInterface(type, BeskarValidatableMetadata);

   private static string SanitizeIdentifier(string raw)
   {
      if (string.IsNullOrWhiteSpace(raw))
      {
         return "Generated";
      }

      var sb = new StringBuilder(raw.Length);
      var capitalizeNext = true;

      for (var i = 0; i < raw.Length; i++)
      {
         var c = raw[i];

         if (char.IsLetterOrDigit(c))
         {
            sb.Append(capitalizeNext ? char.ToUpperInvariant(c) : c);
            capitalizeNext = false;
         }
         else
         {
            capitalizeNext = true;
         }
      }

      if (sb.Length == 0 || char.IsDigit(sb[0]))
      {
         sb.Insert(0, '_');
      }

      return sb.ToString();
   }
}
