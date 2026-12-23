using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator;

public sealed partial class ValidationGenerator
{
   private const string AttrNs = "Beskar.Validation.Contracts.Attributes.";
   private const string ModelsNs = "Beskar.Validation.Contracts.Models.";
   private const string InterfacesNs = "Beskar.Validation.Contracts.Interfaces.";

   internal const string ValidateAttributeMetadata = AttrNs + "ValidateAttribute";
   internal const string ValidationModuleAttributeMetadata = AttrNs + "ValidationModuleAttribute";
   internal const string RequiredAttributeMetadata = AttrNs + "RequiredAttribute";
   internal const string NotNullAttributeMetadata = AttrNs + "NotNullAttribute";
   internal const string NotEmptyAttributeMetadata = AttrNs + "NotEmptyAttribute";
   internal const string NotDefaultAttributeMetadata = AttrNs + "NotDefaultAttribute";
   internal const string MustBeSpecifiedAttributeMetadata = AttrNs + "MustBeSpecifiedAttribute";
   internal const string DisallowExplicitNullAttributeMetadata = AttrNs + "DisallowExplicitNullAttribute";
   internal const string AllowExplicitNullAttributeMetadata = AttrNs + "AllowExplicitNullAttribute";
   internal const string SkipValidationAttributeMetadata = AttrNs + "SkipValidationAttribute";
   internal const string SensitiveAttributeMetadata = AttrNs + "SensitiveAttribute";
   internal const string ValidationNameAttributeMetadata = AttrNs + "ValidationNameAttribute";

   internal const string LengthAttributeMetadata = AttrNs + "LengthAttribute";
   internal const string MinLengthAttributeMetadata = AttrNs + "MinLengthAttribute";
   internal const string MaxLengthAttributeMetadata = AttrNs + "MaxLengthAttribute";
   internal const string ExactLengthAttributeMetadata = AttrNs + "ExactLengthAttribute";

   internal const string RangeAttributeMetadata = AttrNs + "RangeAttribute";
   internal const string MinAttributeMetadata = AttrNs + "MinAttribute";
   internal const string MaxAttributeMetadata = AttrNs + "MaxAttribute";
   internal const string GreaterThanAttributeMetadata = AttrNs + "GreaterThanAttribute";
   internal const string LessThanAttributeMetadata = AttrNs + "LessThanAttribute";
   internal const string PositiveAttributeMetadata = AttrNs + "PositiveAttribute";
   internal const string NonNegativeAttributeMetadata = AttrNs + "NonNegativeAttribute";
   internal const string NegativeAttributeMetadata = AttrNs + "NegativeAttribute";
   internal const string NonPositiveAttributeMetadata = AttrNs + "NonPositiveAttribute";
   internal const string FiniteAttributeMetadata = AttrNs + "FiniteAttribute";
   internal const string PrecisionScaleAttributeMetadata = AttrNs + "PrecisionScaleAttribute";
   internal const string MultipleOfAttributeMetadata = AttrNs + "MultipleOfAttribute";

   internal const string EmailAttributeMetadata = AttrNs + "EmailAttribute";
   internal const string UrlAttributeMetadata = AttrNs + "UrlAttribute";
   internal const string IpAddressAttributeMetadata = AttrNs + "IpAddressAttribute";
   internal const string HostnameAttributeMetadata = AttrNs + "HostnameAttribute";
   internal const string PhoneNumberAttributeMetadata = AttrNs + "PhoneNumberAttribute";
   internal const string CreditCardAttributeMetadata = AttrNs + "CreditCardAttribute";
   internal const string IbanAttributeMetadata = AttrNs + "IbanAttribute";
   internal const string IsoCountryCodeAttributeMetadata = AttrNs + "IsoCountryCodeAttribute";
   internal const string IsoCurrencyCodeAttributeMetadata = AttrNs + "IsoCurrencyCodeAttribute";
   internal const string Bcp47LanguageAttributeMetadata = AttrNs + "Bcp47LanguageAttribute";
   internal const string GuidFormatAttributeMetadata = AttrNs + "GuidFormatAttribute";
   internal const string Base64AttributeMetadata = AttrNs + "Base64Attribute";
   internal const string Base64UrlAttributeMetadata = AttrNs + "Base64UrlAttribute";
   internal const string HexAttributeMetadata = AttrNs + "HexAttribute";
   internal const string JsonStringAttributeMetadata = AttrNs + "JsonStringAttribute";
   internal const string SlugAttributeMetadata = AttrNs + "SlugAttribute";
   internal const string SemVerAttributeMetadata = AttrNs + "SemVerAttribute";

   internal const string AsciiAttributeMetadata = AttrNs + "AsciiAttribute";
   internal const string AlphaAttributeMetadata = AttrNs + "AlphaAttribute";
   internal const string AlphaNumericAttributeMetadata = AttrNs + "AlphaNumericAttribute";
   internal const string DigitsOnlyAttributeMetadata = AttrNs + "DigitsOnlyAttribute";
   internal const string NoWhitespaceAttributeMetadata = AttrNs + "NoWhitespaceAttribute";
   internal const string NoControlCharsAttributeMetadata = AttrNs + "NoControlCharsAttribute";
   internal const string TrimmedAttributeMetadata = AttrNs + "TrimmedAttribute";
   internal const string StartsWithAttributeMetadata = AttrNs + "StartsWithAttribute";
   internal const string EndsWithAttributeMetadata = AttrNs + "EndsWithAttribute";
   internal const string ContainsAttributeMetadata = AttrNs + "ContainsAttribute";
   internal const string DoesNotContainAttributeMetadata = AttrNs + "DoesNotContainAttribute";
   internal const string PatternAttributeMetadata = AttrNs + "PatternAttribute";
   internal const string AllowedValuesAttributeMetadata = AttrNs + "AllowedValuesAttribute";
   internal const string DisallowedValuesAttributeMetadata = AttrNs + "DisallowedValuesAttribute";
   internal const string ParsableAttributeMetadata = AttrNs + "ParsableAttribute";
   internal const string DefinedEnumAttributeMetadata = AttrNs + "DefinedEnumAttribute";
   internal const string ValidTypeSafeIdAttributeMetadata = AttrNs + "ValidTypeSafeIdAttribute";

   internal const string InPastAttributeMetadata = AttrNs + "InPastAttribute";
   internal const string InFutureAttributeMetadata = AttrNs + "InFutureAttribute";
   internal const string WithinPastAttributeMetadata = AttrNs + "WithinPastAttribute";
   internal const string WithinFutureAttributeMetadata = AttrNs + "WithinFutureAttribute";
   internal const string MinAgeAttributeMetadata = AttrNs + "MinAgeAttribute";
   internal const string MaxAgeAttributeMetadata = AttrNs + "MaxAgeAttribute";

   internal const string EqualToPropertyAttributeMetadata = AttrNs + "EqualToPropertyAttribute";
   internal const string NotEqualToPropertyAttributeMetadata = AttrNs + "NotEqualToPropertyAttribute";
   internal const string GreaterThanPropertyAttributeMetadata = AttrNs + "GreaterThanPropertyAttribute";
   internal const string GreaterThanOrEqualToPropertyAttributeMetadata = AttrNs + "GreaterThanOrEqualToPropertyAttribute";
   internal const string LessThanPropertyAttributeMetadata = AttrNs + "LessThanPropertyAttribute";
   internal const string LessThanOrEqualToPropertyAttributeMetadata = AttrNs + "LessThanOrEqualToPropertyAttribute";
   internal const string RequiredIfAttributeMetadata = AttrNs + "RequiredIfAttribute";
   internal const string RequiredUnlessAttributeMetadata = AttrNs + "RequiredUnlessAttribute";
   internal const string ProhibitedIfAttributeMetadata = AttrNs + "ProhibitedIfAttribute";

   internal const string MutuallyExclusiveAttributeMetadata = AttrNs + "MutuallyExclusiveAttribute";
   internal const string AtLeastOneRequiredAttributeMetadata = AttrNs + "AtLeastOneRequiredAttribute";
   internal const string AllOrNoneAttributeMetadata = AttrNs + "AllOrNoneAttribute";

   internal const string ValidateNestedAttributeMetadata = AttrNs + "ValidateNestedAttribute";
   internal const string ValidateEachAttributeMetadata = AttrNs + "ValidateEachAttribute";
   internal const string UniqueItemsAttributeMetadata = AttrNs + "UniqueItemsAttribute";
   internal const string ItemNotNullAttributeMetadata = AttrNs + "ItemNotNullAttribute";
   internal const string ItemNotEmptyAttributeMetadata = AttrNs + "ItemNotEmptyAttribute";
   internal const string ItemLengthAttributeMetadata = AttrNs + "ItemLengthAttribute";
   internal const string ItemRangeAttributeMetadata = AttrNs + "ItemRangeAttribute";
   internal const string ItemEmailAttributeMetadata = AttrNs + "ItemEmailAttribute";
   internal const string ItemDefinedEnumAttributeMetadata = AttrNs + "ItemDefinedEnumAttribute";
   internal const string ItemValidTypeSafeIdAttributeMetadata = AttrNs + "ItemValidTypeSafeIdAttribute";
   internal const string CustomRuleAttributeMetadata = AttrNs + "CustomRuleAttribute";

   internal const string PatchTypeMetadata = ModelsNs + "Patch`1";
   internal const string OptionalTypeMetadata = ModelsNs + "Optional`1";
   internal const string ValidationContextMetadata = ModelsNs + "ValidationContext";
   internal const string BeskarValidatableMetadata = InterfacesNs + "IBeskarValidatable";
   internal const string CustomValidatableMetadata = InterfacesNs + "ICustomValidatable";

   internal const string TypeSafeIdAttributeMetadata = "Beskar.Memory.Code.TypeIdGenerator.Attributes.TypeSafeIdAttribute";
   internal const string TypeSafeIdentifierInterfaceMetadata = "Beskar.Memory.Code.TypeIdGenerator.Interfaces.ITypeSafeIdentifier`1";
   internal const string FastEnumAttributeMetadata = "Beskar.Memory.Code.EnumGenerator.Attributes.FastEnumAttribute";
   internal const string JsonPropertyNameAttributeMetadata = "System.Text.Json.Serialization.JsonPropertyNameAttribute";
   internal const string FlagsAttributeMetadata = "System.FlagsAttribute";
   internal const string SpanParsableInterfaceMetadata = "System.ISpanParsable`1";

   internal static string GetMetadataName(INamedTypeSymbol symbol)
   {
      var ns = symbol.ContainingNamespace;
      var nsStr = ns is null || ns.IsGlobalNamespace ? string.Empty : ns.ToDisplayString() + ".";

      if (symbol.ContainingType is not null)
      {
         return GetMetadataName(symbol.ContainingType) + "+" + symbol.MetadataName;
      }

      return nsStr + symbol.MetadataName;
   }

   internal static bool HasMetadataName(INamedTypeSymbol? symbol, string expected)
      => symbol is not null && string.Equals(GetMetadataName(symbol), expected, StringComparison.Ordinal);

   internal static AttributeData? FindAttribute(ISymbol symbol, string metadataName)
   {
      var attrs = symbol.GetAttributes();

      for (var i = 0; i < attrs.Length; i++)
      {
         if (HasMetadataName(attrs[i].AttributeClass, metadataName))
         {
            return attrs[i];
         }
      }

      return null;
   }

   internal static bool HasAttribute(ISymbol symbol, string metadataName)
      => FindAttribute(symbol, metadataName) is not null;
}
