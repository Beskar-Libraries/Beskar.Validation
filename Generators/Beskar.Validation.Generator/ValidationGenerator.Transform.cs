using Beskar.Validation.Generator.Helpers.Diagnostics;
using Beskar.Validation.Generator.Helpers.Memory;
using Beskar.Validation.Generator.Models;
using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator;

public sealed partial class ValidationGenerator
{
   private static ValidatedMemberSpec? AnalyzeMember(
      INamedTypeSymbol declaringType,
      ISymbol memberSymbol,
      Dictionary<string, IParameterSymbol> primaryCtorParams,
      Dictionary<string, ISymbol> memberLookup,
      bool autoValidateNested,
      bool useJsonPropertyNames,
      bool declaringTypeIsOpenGeneric,
      HashSet<string> requiredUsings,
      List<WrapperJsonTypeSpec> wrapperJsonTypes,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics,
      CancellationToken ct)
   {
      ct.ThrowIfCancellationRequested();

      var memberType = memberSymbol is IPropertySymbol propSym
         ? propSym.Type
         : ((IFieldSymbol)memberSymbol).Type;

      if (memberType.TypeKind == TypeKind.Error)
      {
         return null;
      }

      var attrs = CollectMergedAttributes(memberSymbol, primaryCtorParams);
      var memberName = memberSymbol.Name;
      var displayName = ResolveDisplayName(memberName, attrs, useJsonPropertyNames);
      var isSensitive = HasAttr(attrs, SensitiveAttributeMetadata) || HasAttr(attrs, CreditCardAttributeMetadata);
      var allowExplicitNull = HasAttr(attrs, AllowExplicitNullAttributeMetadata);
      var skipValidation = HasAttr(attrs, SkipValidationAttributeMetadata);

      UnwrapMemberType(
         memberType,
         out var wrapperKind,
         out var nullableKind,
         out var unwrappedType,
         out var jsonInnerType);

      if (wrapperKind != WrapperKindSpec.None
         && !declaringTypeIsOpenGeneric
         && jsonInnerType is not null
         && !ContainsTypeParameter(jsonInnerType)
         && IsEffectivelyAccessibleInternal(jsonInnerType, declaringType.ContainingAssembly))
      {
         var innerFullName = FormatTypeWithNullability(jsonInnerType);
         string? tidUnderlying = null;
         var isWrapperPublic = IsEffectivelyPublic(jsonInnerType);

         if (unwrappedType is INamedTypeSymbol innerNamed && TryResolveTypeSafeIdUnderlying(innerNamed, out var uType))
         {
            if (IsEffectivelyAccessibleInternal(uType, declaringType.ContainingAssembly))
            {
               tidUnderlying = uType.ToDisplayString(FullyQualifiedFormat);
               isWrapperPublic = isWrapperPublic && IsEffectivelyPublic(uType);
            }
         }

         wrapperJsonTypes.Add(new WrapperJsonTypeSpec(wrapperKind, innerFullName, isWrapperPublic, tidUnderlying));
      }

      ClassifyValueType(
         unwrappedType,
         out var valueCategory,
         out var typeSafeIdUnderlyingTypeName,
         out var fastEnumNs,
         out var enumMembers,
         out var flagsAllBitsMask,
         out var elemType,
         out var dictKeyTypeName);

      if (fastEnumNs is not null)
      {
         requiredUsings.Add(fastEnumNs);
      }

      string? elemTypeName = null;
      var elemCategory = ValueCategorySpec.Other;
      var elemNullableKind = NullableKindSpec.NonNullableRef;
      var elemIsValidatable = false;
      string? elemFastEnumNs = null;
      string? elemTypeSafeIdUnderlying = null;
      var elemEnumMembers = Array.Empty<EnumMemberInfoSpec>();
      ulong elemFlagsMask = 0;

      if (elemType is not null)
      {
         UnwrapNullableOnly(elemType, out elemNullableKind, out var unwrappedElem);
         elemTypeName = unwrappedElem.ToDisplayString(FullyQualifiedFormat);
         elemIsValidatable = IsValidatableType(unwrappedElem);

         ClassifyValueType(
            unwrappedElem,
            out elemCategory,
            out elemTypeSafeIdUnderlying,
            out elemFastEnumNs,
            out elemEnumMembers,
            out elemFlagsMask,
            out _,
            out _);

         if (elemFastEnumNs is not null)
         {
            requiredUsings.Add(elemFastEnumNs);
         }
      }

      var isValidatableNested = !IsCollectionCategory(valueCategory) && IsValidatableType(unwrappedType);
      var rules = new List<ValidationRuleSpec>(attrs.Count);
      var customRules = new List<CustomRuleMethodSpec>();
      var hasExplicitNested = false;
      var hasExplicitEach = false;

      for (var i = 0; i < attrs.Count; i++)
      {
         ct.ThrowIfCancellationRequested();
         var attr = attrs[i];

         if (attr.AttributeClass is null)
         {
            continue;
         }

         var meta = GetMetadataName(attr.AttributeClass);

         if (string.Equals(meta, CustomRuleAttributeMetadata, StringComparison.Ordinal))
         {
            var custom = AnalyzeCustomRuleAttribute(declaringType, memberSymbol, displayName, unwrappedType, attr, diagnostics);

            if (custom.HasValue)
            {
               customRules.Add(custom.Value);
            }

            continue;
         }

         if (string.Equals(meta, ValidateNestedAttributeMetadata, StringComparison.Ordinal))
         {
            hasExplicitNested = true;
         }
         else if (string.Equals(meta, ValidateEachAttributeMetadata, StringComparison.Ordinal))
         {
            hasExplicitEach = true;
         }

         var rule = ParseMemberRuleAttribute(
            declaringType,
            memberSymbol,
            meta,
            attr,
            unwrappedType,
            wrapperKind,
            nullableKind,
            valueCategory,
            elemType,
            elemCategory,
            elemIsValidatable,
            isValidatableNested,
            memberLookup,
            diagnostics);

         if (rule.HasValue)
         {
            rules.Add(rule.Value);
         }
      }

      var shouldAutoNested = autoValidateNested
         && !skipValidation
         && isValidatableNested
         && !hasExplicitNested;

      var shouldAutoEach = autoValidateNested
         && !skipValidation
         && IsCollectionCategory(valueCategory)
         && elemIsValidatable
         && !hasExplicitEach;

      if (shouldAutoEach)
      {
         rules.Add(CreateSimpleRule(ValidationRuleKindSpec.ValidateEach));
      }

      var needsImplicitPatchNullCheck = wrapperKind != WrapperKindSpec.None
         && !allowExplicitNull
         && nullableKind is NullableKindSpec.NonNullableValue or NullableKindSpec.NonNullableRef;

      if (rules.Count == 0
         && customRules.Count == 0
         && !shouldAutoNested
         && !needsImplicitPatchNullCheck)
      {
         return null;
      }

      return new ValidatedMemberSpec(
         MemberName: memberName,
         DisplayName: displayName,
         FullTypeName: memberType.ToDisplayString(FullyQualifiedFormat),
         UnwrappedTypeName: unwrappedType.ToDisplayString(FullyQualifiedFormat),
         WrapperKind: wrapperKind,
         NullableKind: nullableKind,
         ValueCategory: valueCategory,
         TypeSafeIdUnderlyingTypeName: typeSafeIdUnderlyingTypeName,
         FastEnumNamespace: fastEnumNs,
         IsSensitive: isSensitive,
         AllowExplicitNull: allowExplicitNull,
         SkipValidation: skipValidation,
         IsValidatableNested: isValidatableNested,
         AutoValidateNested: shouldAutoNested,
         CollectionElementTypeName: elemTypeName,
         CollectionElementCategory: elemCategory,
         CollectionElementNullableKind: elemNullableKind,
         CollectionElementIsValidatable: elemIsValidatable,
         CollectionElementFastEnumNamespace: elemFastEnumNs,
         CollectionElementTypeSafeIdUnderlyingTypeName: elemTypeSafeIdUnderlying,
         CollectionElementEnumMembers: new SequenceArray<EnumMemberInfoSpec>(elemEnumMembers),
         CollectionElementFlagsMask: elemFlagsMask,
         DictionaryKeyTypeName: dictKeyTypeName,
         EnumMembers: new SequenceArray<EnumMemberInfoSpec>(enumMembers),
         FlagsAllBitsMask: flagsAllBitsMask,
         Rules: new SequenceArray<ValidationRuleSpec>(rules.ToArray()),
         CustomRules: new SequenceArray<CustomRuleMethodSpec>(customRules.ToArray()));
   }

   private static List<AttributeData> CollectMergedAttributes(
      ISymbol memberSymbol,
      Dictionary<string, IParameterSymbol> primaryCtorParams)
   {
      var list = new List<AttributeData>();

      if (memberSymbol is IPropertySymbol propSym && propSym.IsOverride)
      {
         var baseProps = new List<IPropertySymbol>();
         var overridden = propSym.OverriddenProperty;

         while (overridden is not null)
         {
            if (overridden.ContainingType is not null
               && (HasAttribute(overridden.ContainingType, ValidateAttributeMetadata)
                  || ImplementsInterface(overridden.ContainingType, InterfacesNs + "IStaticValidatable`1")))
            {
               break;
            }

            baseProps.Add(overridden);
            overridden = overridden.OverriddenProperty;
         }

         for (var b = baseProps.Count - 1; b >= 0; b--)
         {
            var baseAttrs = baseProps[b].GetAttributes();

            for (var a = 0; a < baseAttrs.Length; a++)
            {
               list.Add(baseAttrs[a]);
            }
         }
      }

      var direct = memberSymbol.GetAttributes();

      for (var i = 0; i < direct.Length; i++)
      {
         list.Add(direct[i]);
      }

      if (memberSymbol is IPropertySymbol && primaryCtorParams.TryGetValue(memberSymbol.Name, out var param))
      {
         var paramAttrs = param.GetAttributes();

         for (var i = 0; i < paramAttrs.Length; i++)
         {
            list.Add(paramAttrs[i]);
         }
      }

      return list;
   }

   private static bool HasAttr(List<AttributeData> attrs, string metadataName)
   {
      for (var i = 0; i < attrs.Count; i++)
      {
         if (HasMetadataName(attrs[i].AttributeClass, metadataName))
         {
            return true;
         }
      }

      return false;
   }

   private static string ResolveDisplayName(string memberName, List<AttributeData> attrs, bool useJsonPropertyNames)
   {
      for (var i = 0; i < attrs.Count; i++)
      {
         if (HasMetadataName(attrs[i].AttributeClass, ValidationNameAttributeMetadata)
            && attrs[i].ConstructorArguments.Length > 0
            && attrs[i].ConstructorArguments[0].Value is string custom
            && !string.IsNullOrEmpty(custom))
         {
            return custom;
         }
      }

      if (useJsonPropertyNames)
      {
         for (var i = 0; i < attrs.Count; i++)
         {
            if (HasMetadataName(attrs[i].AttributeClass, JsonPropertyNameAttributeMetadata)
               && attrs[i].ConstructorArguments.Length > 0
               && attrs[i].ConstructorArguments[0].Value is string jsonName
               && !string.IsNullOrEmpty(jsonName))
            {
               return jsonName;
            }
         }
      }

      return memberName;
   }

   private static void UnwrapMemberType(
      ITypeSymbol type,
      out WrapperKindSpec wrapperKind,
      out NullableKindSpec nullableKind,
      out ITypeSymbol unwrappedType,
      out ITypeSymbol? jsonInnerType)
   {
      wrapperKind = WrapperKindSpec.None;
      jsonInnerType = null;
      var inner = type;

      if (type is INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } named)
      {
         var origMeta = GetMetadataName(named.OriginalDefinition);

         if (string.Equals(origMeta, PatchTypeMetadata, StringComparison.Ordinal))
         {
            wrapperKind = WrapperKindSpec.Patch;
            inner = named.TypeArguments[0];
            jsonInnerType = inner;
         }
         else if (string.Equals(origMeta, OptionalTypeMetadata, StringComparison.Ordinal))
         {
            wrapperKind = WrapperKindSpec.Optional;
            inner = named.TypeArguments[0];
            jsonInnerType = inner;
         }
      }

      UnwrapNullableOnly(inner, out nullableKind, out unwrappedType);
   }

   private static void UnwrapNullableOnly(
      ITypeSymbol type,
      out NullableKindSpec nullableKind,
      out ITypeSymbol unwrappedType)
   {
      if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullableValue)
      {
         nullableKind = NullableKindSpec.NullableValue;
         unwrappedType = nullableValue.TypeArguments[0];
         return;
      }

      if (type.IsValueType)
      {
         nullableKind = NullableKindSpec.NonNullableValue;
         unwrappedType = type;
         return;
      }

      nullableKind = type.NullableAnnotation switch
      {
         NullableAnnotation.Annotated => NullableKindSpec.NullableRef,
         NullableAnnotation.NotAnnotated => NullableKindSpec.NonNullableRef,
         _ => NullableKindSpec.ObliviousRef
      };

      unwrappedType = type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
   }

   private static string FormatTypeWithNullability(ITypeSymbol type)
   {
      if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullableVal)
      {
         return nullableVal.TypeArguments[0].ToDisplayString(FullyQualifiedFormat) + "?";
      }

      return type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(FullyQualifiedFormat);
   }

   private static bool ContainsTypeParameter(ITypeSymbol symbol)
   {
      if (symbol.TypeKind == TypeKind.TypeParameter)
      {
         return true;
      }

      if (symbol is IArrayTypeSymbol arr)
      {
         return ContainsTypeParameter(arr.ElementType);
      }

      if (symbol is INamedTypeSymbol named)
      {
         for (var i = 0; i < named.TypeArguments.Length; i++)
         {
            if (ContainsTypeParameter(named.TypeArguments[i]))
            {
               return true;
            }
         }

         if (named.ContainingType is not null && ContainsTypeParameter(named.ContainingType))
         {
            return true;
         }
      }

      return false;
   }

   private static void ClassifyValueType(
      ITypeSymbol type,
      out ValueCategorySpec category,
      out string? typeSafeIdUnderlyingTypeName,
      out string? fastEnumNamespace,
      out EnumMemberInfoSpec[] enumMembers,
      out ulong flagsAllBitsMask,
      out ITypeSymbol? elementType,
      out string? dictKeyTypeName)
   {
      typeSafeIdUnderlyingTypeName = null;
      fastEnumNamespace = null;
      enumMembers = [];
      flagsAllBitsMask = 0;
      elementType = null;
      dictKeyTypeName = null;

      switch (type.SpecialType)
      {
         case SpecialType.System_String:
            category = ValueCategorySpec.String;
            return;
         case SpecialType.System_Boolean:
            category = ValueCategorySpec.Boolean;
            return;
         case SpecialType.System_Char:
            category = ValueCategorySpec.Char;
            return;
         case SpecialType.System_SByte:
         case SpecialType.System_Int16:
         case SpecialType.System_Int32:
         case SpecialType.System_Int64:
         case SpecialType.System_IntPtr:
            category = ValueCategorySpec.SignedInt;
            return;
         case SpecialType.System_Byte:
         case SpecialType.System_UInt16:
         case SpecialType.System_UInt32:
         case SpecialType.System_UInt64:
         case SpecialType.System_UIntPtr:
            category = ValueCategorySpec.UnsignedInt;
            return;
         case SpecialType.System_Single:
            category = ValueCategorySpec.Float;
            return;
         case SpecialType.System_Double:
            category = ValueCategorySpec.Double;
            return;
         case SpecialType.System_Decimal:
            category = ValueCategorySpec.Decimal;
            return;
         case SpecialType.System_DateTime:
            category = ValueCategorySpec.DateTime;
            return;
      }

      if (type is IArrayTypeSymbol arr)
      {
         category = ValueCategorySpec.Array;
         elementType = arr.ElementType;
         return;
      }

      if (type is INamedTypeSymbol named)
      {
         var meta = GetMetadataName(named.OriginalDefinition);

         switch (meta)
         {
            case "System.Guid":
               category = ValueCategorySpec.Guid;
               return;
            case "System.DateTimeOffset":
               category = ValueCategorySpec.DateTimeOffset;
               return;
            case "System.DateOnly":
               category = ValueCategorySpec.DateOnly;
               return;
            case "System.TimeOnly":
               category = ValueCategorySpec.TimeOnly;
               return;
            case "System.TimeSpan":
               category = ValueCategorySpec.TimeSpan;
               return;
            case "System.Half":
               category = ValueCategorySpec.Half;
               return;
            case "System.Int128":
               category = ValueCategorySpec.SignedInt;
               return;
            case "System.UInt128":
               category = ValueCategorySpec.UnsignedInt;
               return;
            case "System.ReadOnlyMemory`1":
               category = ValueCategorySpec.ReadOnlyMemory;
               elementType = named.TypeArguments[0];
               return;
            case "System.Memory`1":
               category = ValueCategorySpec.Memory;
               elementType = named.TypeArguments[0];
               return;
         }

         if (named.TypeKind == TypeKind.Enum)
         {
            ExtractEnumInfo(named, out enumMembers, out flagsAllBitsMask);

            if (HasAttribute(named, FlagsAttributeMetadata))
            {
               category = ValueCategorySpec.FlagsEnum;
               return;
            }

            if (HasAttribute(named, FastEnumAttributeMetadata))
            {
               category = ValueCategorySpec.FastEnum;

               if (named.ContainingNamespace is { IsGlobalNamespace: false } enumNs)
               {
                  fastEnumNamespace = EscapeNamespace(enumNs);
               }

               return;
            }

            category = ValueCategorySpec.Enum;
            return;
         }

         if (TryResolveTypeSafeIdUnderlying(named, out var underlying))
         {
            typeSafeIdUnderlyingTypeName = underlying.ToDisplayString(FullyQualifiedFormat);

            if (string.Equals(GetMetadataName(underlying), "System.Guid", StringComparison.Ordinal))
            {
               category = ValueCategorySpec.TypeSafeIdGuid;
            }
            else if (underlying.SpecialType is SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_Int32 or SpecialType.System_Int64
               || string.Equals(GetMetadataName(underlying), "System.Int128", StringComparison.Ordinal))
            {
               category = ValueCategorySpec.TypeSafeIdSigned;
            }
            else if (underlying.SpecialType is SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64
               || string.Equals(GetMetadataName(underlying), "System.UInt128", StringComparison.Ordinal))
            {
               category = ValueCategorySpec.TypeSafeIdUnsigned;
            }
            else
            {
               category = ValueCategorySpec.TypeSafeIdOther;
            }

            return;
         }

         if (TryResolveDictionary(named, out var keyType, out var valType))
         {
            category = ValueCategorySpec.Dictionary;
            dictKeyTypeName = keyType.ToDisplayString(FullyQualifiedFormat);
            elementType = valType;
            return;
         }

         if (TryResolveCollection(named, out var colCat, out var colElem))
         {
            category = colCat;
            elementType = colElem;
            return;
         }
      }

      category = ValueCategorySpec.Other;
   }

   private static void ExtractEnumInfo(
      INamedTypeSymbol enumSymbol,
      out EnumMemberInfoSpec[] members,
      out ulong allBitsMask)
   {
      var rawMembers = enumSymbol.GetMembers();
      var list = new List<EnumMemberInfoSpec>(rawMembers.Length);
      ulong mask = 0;

      for (var i = 0; i < rawMembers.Length; i++)
      {
         if (rawMembers[i] is IFieldSymbol { HasConstantValue: true } field)
         {
            var uVal = ToUnsignedEnumValue(field.ConstantValue);
            mask |= uVal;
            list.Add(new EnumMemberInfoSpec(field.Name, uVal));
         }
      }

      members = list.ToArray();
      allBitsMask = mask;
   }

   private static ulong ToUnsignedEnumValue(object? value)
      => value switch
      {
         byte b => b,
         sbyte sb => unchecked((ulong)sb),
         short s => unchecked((ulong)s),
         ushort us => us,
         int i => unchecked((ulong)i),
         uint ui => ui,
         long l => unchecked((ulong)l),
         ulong ul => ul,
         _ => 0UL
      };

   private static bool TryResolveTypeSafeIdUnderlying(INamedTypeSymbol named, out INamedTypeSymbol underlying)
   {
      var ifaces = named.AllInterfaces;

      for (var i = 0; i < ifaces.Length; i++)
      {
         var iface = ifaces[i];

         if (iface.TypeArguments.Length == 1
            && HasMetadataName(iface.OriginalDefinition, TypeSafeIdentifierInterfaceMetadata)
            && iface.TypeArguments[0] is INamedTypeSymbol u)
         {
            underlying = u;
            return true;
         }
      }

      if (HasAttribute(named, TypeSafeIdAttributeMetadata))
      {
         for (var i = 0; i < named.InstanceConstructors.Length; i++)
         {
            var ctor = named.InstanceConstructors[i];

            if (ctor.Parameters.Length == 1 && ctor.Parameters[0].Type is INamedTypeSymbol paramType)
            {
               underlying = paramType;
               return true;
            }
         }
      }

      underlying = null!;
      return false;
   }

   private static bool TryResolveDictionary(INamedTypeSymbol named, out ITypeSymbol keyType, out ITypeSymbol valueType)
   {
      if (IsDictionaryInterface(named, out keyType, out valueType))
      {
         return true;
      }

      var ifaces = named.AllInterfaces;

      for (var i = 0; i < ifaces.Length; i++)
      {
         if (IsDictionaryInterface(ifaces[i], out keyType, out valueType))
         {
            return true;
         }
      }

      keyType = null!;
      valueType = null!;
      return false;
   }

   private static bool IsDictionaryInterface(INamedTypeSymbol symbol, out ITypeSymbol keyType, out ITypeSymbol valueType)
   {
      if (symbol.TypeArguments.Length == 2)
      {
         var meta = GetMetadataName(symbol.OriginalDefinition);

         if (string.Equals(meta, "System.Collections.Generic.IReadOnlyDictionary`2", StringComparison.Ordinal)
            || string.Equals(meta, "System.Collections.Generic.IDictionary`2", StringComparison.Ordinal)
            || string.Equals(meta, "System.Collections.Generic.Dictionary`2", StringComparison.Ordinal))
         {
            keyType = symbol.TypeArguments[0];
            valueType = symbol.TypeArguments[1];
            return true;
         }
      }

      keyType = null!;
      valueType = null!;
      return false;
   }

   private static bool TryResolveCollection(INamedTypeSymbol named, out ValueCategorySpec category, out ITypeSymbol elementType)
   {
      var selfMeta = GetMetadataName(named.OriginalDefinition);

      if (named.TypeArguments.Length == 1)
      {
         if (string.Equals(selfMeta, "System.Collections.Generic.List`1", StringComparison.Ordinal))
         {
            category = ValueCategorySpec.List;
            elementType = named.TypeArguments[0];
            return true;
         }

         if (string.Equals(selfMeta, "System.Collections.Generic.IReadOnlyList`1", StringComparison.Ordinal)
            || string.Equals(selfMeta, "System.Collections.Generic.IList`1", StringComparison.Ordinal))
         {
            category = ValueCategorySpec.ReadOnlyList;
            elementType = named.TypeArguments[0];
            return true;
         }

         if (string.Equals(selfMeta, "System.Collections.Generic.IReadOnlyCollection`1", StringComparison.Ordinal)
            || string.Equals(selfMeta, "System.Collections.Generic.ICollection`1", StringComparison.Ordinal))
         {
            category = ValueCategorySpec.Collection;
            elementType = named.TypeArguments[0];
            return true;
         }

         if (string.Equals(selfMeta, "System.Collections.Generic.IEnumerable`1", StringComparison.Ordinal))
         {
            category = ValueCategorySpec.Enumerable;
            elementType = named.TypeArguments[0];
            return true;
         }
      }

      ITypeSymbol? foundReadOnlyListElem = null;
      ITypeSymbol? foundCollectionElem = null;
      ITypeSymbol? foundEnumerableElem = null;

      var ifaces = named.AllInterfaces;

      for (var i = 0; i < ifaces.Length; i++)
      {
         var iface = ifaces[i];

         if (iface.TypeArguments.Length != 1)
         {
            continue;
         }

         var meta = GetMetadataName(iface.OriginalDefinition);

         if (string.Equals(meta, "System.Collections.Generic.IReadOnlyList`1", StringComparison.Ordinal)
            || string.Equals(meta, "System.Collections.Generic.IList`1", StringComparison.Ordinal))
         {
            foundReadOnlyListElem ??= iface.TypeArguments[0];
         }
         else if (string.Equals(meta, "System.Collections.Generic.IReadOnlyCollection`1", StringComparison.Ordinal)
            || string.Equals(meta, "System.Collections.Generic.ICollection`1", StringComparison.Ordinal))
         {
            foundCollectionElem ??= iface.TypeArguments[0];
         }
         else if (string.Equals(meta, "System.Collections.Generic.IEnumerable`1", StringComparison.Ordinal))
         {
            foundEnumerableElem ??= iface.TypeArguments[0];
         }
      }

      if (foundReadOnlyListElem is not null && HasPublicCountAndIntIndexer(named))
      {
         category = ValueCategorySpec.ReadOnlyList;
         elementType = foundReadOnlyListElem;
         return true;
      }

      if (foundCollectionElem is not null && HasPublicCountProperty(named))
      {
         category = ValueCategorySpec.Collection;
         elementType = foundCollectionElem;
         return true;
      }

      var fallbackElem = foundReadOnlyListElem ?? foundCollectionElem ?? foundEnumerableElem;

      if (fallbackElem is not null)
      {
         category = ValueCategorySpec.Enumerable;
         elementType = fallbackElem;
         return true;
      }

      category = ValueCategorySpec.Other;
      elementType = null!;
      return false;
   }

   private static bool HasPublicCountProperty(INamedTypeSymbol symbol)
   {
      var current = symbol;

      while (current is not null && current.SpecialType == SpecialType.None)
      {
         var members = current.GetMembers("Count");

         for (var i = 0; i < members.Length; i++)
         {
            if (members[i] is IPropertySymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: not null, Type.SpecialType: SpecialType.System_Int32 })
            {
               return true;
            }
         }

         current = current.BaseType;
      }

      return false;
   }

   private static bool HasPublicCountAndIntIndexer(INamedTypeSymbol symbol)
   {
      if (!HasPublicCountProperty(symbol))
      {
         return false;
      }

      var current = symbol;

      while (current is not null && current.SpecialType == SpecialType.None)
      {
         var members = current.GetMembers();

         for (var i = 0; i < members.Length; i++)
         {
            if (members[i] is IPropertySymbol { IsIndexer: true, IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: not null, Parameters.Length: 1 } idx
               && idx.Parameters[0].Type.SpecialType == SpecialType.System_Int32)
            {
               return true;
            }
         }

         current = current.BaseType;
      }

      return false;
   }

   internal static bool IsCollectionCategory(ValueCategorySpec category)
      => category is ValueCategorySpec.Array
         or ValueCategorySpec.List
         or ValueCategorySpec.ReadOnlyList
         or ValueCategorySpec.Collection
         or ValueCategorySpec.Enumerable
         or ValueCategorySpec.Dictionary
         or ValueCategorySpec.ReadOnlyMemory
         or ValueCategorySpec.Memory;

   internal static bool IsNumericCategory(ValueCategorySpec category)
      => category is ValueCategorySpec.SignedInt
         or ValueCategorySpec.UnsignedInt
         or ValueCategorySpec.Float
         or ValueCategorySpec.Double
         or ValueCategorySpec.Half
         or ValueCategorySpec.Decimal
         or ValueCategorySpec.TypeSafeIdSigned
         or ValueCategorySpec.TypeSafeIdUnsigned;

   internal static bool IsSignedNumericCategory(ValueCategorySpec category)
      => category is ValueCategorySpec.SignedInt
         or ValueCategorySpec.Float
         or ValueCategorySpec.Double
         or ValueCategorySpec.Half
         or ValueCategorySpec.Decimal
         or ValueCategorySpec.TypeSafeIdSigned;

   internal static bool IsTemporalCategory(ValueCategorySpec category)
      => category is ValueCategorySpec.DateTime
         or ValueCategorySpec.DateTimeOffset
         or ValueCategorySpec.DateOnly;

   internal static bool IsOrderedComparableCategory(ValueCategorySpec category)
      => IsNumericCategory(category)
         || category is ValueCategorySpec.DateTime
         or ValueCategorySpec.DateTimeOffset
         or ValueCategorySpec.DateOnly
         or ValueCategorySpec.TimeOnly
         or ValueCategorySpec.TimeSpan;

   internal static bool IsEnumCategory(ValueCategorySpec category)
      => category is ValueCategorySpec.Enum or ValueCategorySpec.FlagsEnum or ValueCategorySpec.FastEnum;

   internal static bool IsTypeSafeIdCategory(ValueCategorySpec category)
      => category is ValueCategorySpec.TypeSafeIdGuid
         or ValueCategorySpec.TypeSafeIdSigned
         or ValueCategorySpec.TypeSafeIdUnsigned
         or ValueCategorySpec.TypeSafeIdOther;

   private static ValidationRuleSpec CreateSimpleRule(ValidationRuleKindSpec kind)
      => new(
         kind,
         Code: null,
         Message: null,
         Severity: 0,
         RuleSet: null,
         WhenCondition: default,
         UnlessCondition: default,
         Arg1: null,
         Arg2: null,
         IntArg1: 0,
         IntArg2: 0,
         LongArg1: 0,
         BoolArg1: false,
         BoolArg2: false,
         BoolArg3: false,
         TargetPropertyName: null,
         TargetPropertyCategory: ValueCategorySpec.Other,
         TargetPropertyWrapper: WrapperKindSpec.None,
         TargetPropertyNullable: NullableKindSpec.NonNullableValue,
         Values: new SequenceArray<string>([]));
}
