using System.Globalization;
using System.Text.RegularExpressions;
using Beskar.Validation.Generator.Helpers.Diagnostics;
using Beskar.Validation.Generator.Helpers.Memory;
using Beskar.Validation.Generator.Models;
using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator;

public sealed partial class ValidationGenerator
{
   private static ValidationRuleSpec? ParseMemberRuleAttribute(
      INamedTypeSymbol declaringType,
      ISymbol memberSymbol,
      string meta,
      AttributeData attr,
      ITypeSymbol unwrappedType,
      WrapperKindSpec wrapperKind,
      NullableKindSpec nullableKind,
      ValueCategorySpec category,
      ITypeSymbol? elemType,
      ValueCategorySpec elemCategory,
      bool elemIsValidatable,
      bool isValidatableNested,
      Dictionary<string, ISymbol> memberLookup,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics)
   {
      var loc = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? memberSymbol.Locations.FirstOrDefault();
      var shortAttrName = attr.AttributeClass!.Name.EndsWith("Attribute", StringComparison.Ordinal)
         ? attr.AttributeClass.Name.Substring(0, attr.AttributeClass.Name.Length - 9)
         : attr.AttributeClass.Name;

      ExtractCommonRuleArgs(
         declaringType,
         memberSymbol.Name,
         shortAttrName,
         attr,
         loc,
         diagnostics,
         out var code,
         out var message,
         out var severity,
         out var ruleSet,
         out var whenCond,
         out var unlessCond);

      string? arg1 = null;
      string? arg2 = null;
      var intArg1 = 0;
      var intArg2 = 0;
      long longArg1 = 0;
      var boolArg1 = false;
      var boolArg2 = false;
      var boolArg3 = false;
      string? targetPropName = null;
      var targetPropCat = ValueCategorySpec.Other;
      var targetPropWrapper = WrapperKindSpec.None;
      var targetPropNull = NullableKindSpec.NonNullableValue;
      var values = Array.Empty<string>();
      ValidationRuleKindSpec kind;

      switch (meta)
      {
         case RequiredAttributeMetadata:
            kind = ValidationRuleKindSpec.Required;
            boolArg1 = GetNamedBool(attr, "AllowWhitespace", false);
            break;

         case NotNullAttributeMetadata:
            kind = ValidationRuleKindSpec.NotNull;
            break;

         case NotEmptyAttributeMetadata:
            kind = ValidationRuleKindSpec.NotEmpty;
            boolArg1 = GetNamedBool(attr, "AllowWhitespace", false);

            if (category != ValueCategorySpec.String
               && !IsCollectionCategory(category)
               && category is not (ValueCategorySpec.Guid or ValueCategorySpec.DateTime or ValueCategorySpec.DateTimeOffset or ValueCategorySpec.DateOnly or ValueCategorySpec.TimeSpan)
               && !IsTypeSafeIdCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case NotDefaultAttributeMetadata:
            kind = ValidationRuleKindSpec.NotDefault;
            break;

         case MustBeSpecifiedAttributeMetadata:
            kind = ValidationRuleKindSpec.MustBeSpecified;

            if (wrapperKind == WrapperKindSpec.None)
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case DisallowExplicitNullAttributeMetadata:
            kind = ValidationRuleKindSpec.DisallowExplicitNull;
            break;

         case LengthAttributeMetadata:
            kind = ValidationRuleKindSpec.Length;

            if (category != ValueCategorySpec.String && !IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            intArg1 = GetCtorInt(attr, 0);
            intArg2 = GetCtorInt(attr, 1);
            longArg1 = GetNamedByte(attr, "Mode", 0);

            if (intArg1 < 0 || intArg2 < intArg1)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Min must be >= 0 and Max must be >= Min.");
               return null;
            }

            break;

         case MinLengthAttributeMetadata:
            kind = ValidationRuleKindSpec.MinLength;

            if (category != ValueCategorySpec.String && !IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            intArg1 = GetCtorInt(attr, 0);
            longArg1 = GetNamedByte(attr, "Mode", 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Length must be >= 0.");
               return null;
            }

            break;

         case MaxLengthAttributeMetadata:
            kind = ValidationRuleKindSpec.MaxLength;

            if (category != ValueCategorySpec.String && !IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            intArg1 = GetCtorInt(attr, 0);
            longArg1 = GetNamedByte(attr, "Mode", 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Length must be >= 0.");
               return null;
            }

            break;

         case ExactLengthAttributeMetadata:
            kind = ValidationRuleKindSpec.ExactLength;

            if (category != ValueCategorySpec.String && !IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            intArg1 = GetCtorInt(attr, 0);
            longArg1 = GetNamedByte(attr, "Mode", 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Length must be >= 0.");
               return null;
            }

            break;

         case RangeAttributeMetadata:
            kind = ValidationRuleKindSpec.Range;

            if (!IsOrderedComparableCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);
            arg2 = FormatBoundArg(attr.ConstructorArguments[1]);
            boolArg1 = GetNamedBool(attr, "ExclusiveMin", false);
            boolArg2 = GetNamedBool(attr, "ExclusiveMax", false);

            if (!ValidateBoundLiteral(arg1, unwrappedType, category, out var minCmp, out var minDbl, out var isFloatRange)
               || !ValidateBoundLiteral(arg2, unwrappedType, category, out var maxCmp, out var maxDbl, out _))
            {
               diagnostics.Add(DiagnosticIdInvalidBoundLiteral, loc, arg1 + " / " + arg2, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            if (isFloatRange ? (minDbl > maxDbl) : (minCmp > maxCmp))
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Min bound cannot exceed Max bound.");
               return null;
            }

            break;

         case MinAttributeMetadata:
            kind = ValidationRuleKindSpec.Min;

            if (!IsOrderedComparableCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);
            boolArg1 = GetNamedBool(attr, "Exclusive", false);

            if (!ValidateBoundLiteral(arg1, unwrappedType, category, out _, out _, out _))
            {
               diagnostics.Add(DiagnosticIdInvalidBoundLiteral, loc, arg1, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case MaxAttributeMetadata:
            kind = ValidationRuleKindSpec.Max;

            if (!IsOrderedComparableCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);
            boolArg1 = GetNamedBool(attr, "Exclusive", false);

            if (!ValidateBoundLiteral(arg1, unwrappedType, category, out _, out _, out _))
            {
               diagnostics.Add(DiagnosticIdInvalidBoundLiteral, loc, arg1, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case GreaterThanAttributeMetadata:
            kind = ValidationRuleKindSpec.GreaterThan;

            if (!IsOrderedComparableCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);

            if (!ValidateBoundLiteral(arg1, unwrappedType, category, out _, out _, out _))
            {
               diagnostics.Add(DiagnosticIdInvalidBoundLiteral, loc, arg1, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case LessThanAttributeMetadata:
            kind = ValidationRuleKindSpec.LessThan;

            if (!IsOrderedComparableCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);

            if (!ValidateBoundLiteral(arg1, unwrappedType, category, out _, out _, out _))
            {
               diagnostics.Add(DiagnosticIdInvalidBoundLiteral, loc, arg1, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case PositiveAttributeMetadata:
            kind = ValidationRuleKindSpec.Positive;

            if (!IsNumericCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case NonNegativeAttributeMetadata:
            kind = ValidationRuleKindSpec.NonNegative;

            if (!IsNumericCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case NegativeAttributeMetadata:
            kind = ValidationRuleKindSpec.Negative;

            if (!IsSignedNumericCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case NonPositiveAttributeMetadata:
            kind = ValidationRuleKindSpec.NonPositive;

            if (!IsNumericCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case FiniteAttributeMetadata:
            kind = ValidationRuleKindSpec.Finite;

            if (category is not (ValueCategorySpec.Float or ValueCategorySpec.Double or ValueCategorySpec.Half))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case PrecisionScaleAttributeMetadata:
            kind = ValidationRuleKindSpec.PrecisionScale;

            if (category != ValueCategorySpec.Decimal)
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            intArg1 = GetCtorInt(attr, 0);
            intArg2 = GetCtorInt(attr, 1);
            boolArg1 = GetNamedBool(attr, "IgnoreTrailingZeros", false);

            if (intArg1 <= 0 || intArg2 < 0 || intArg2 > intArg1)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Precision must be > 0 and 0 <= Scale <= Precision.");
               return null;
            }

            break;

         case MultipleOfAttributeMetadata:
            kind = ValidationRuleKindSpec.MultipleOf;

            if (!IsNumericCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);

            if (!ValidateBoundLiteral(arg1, unwrappedType, category, out var stepVal, out var stepDbl, out var stepIsFloat)
               || (stepIsFloat ? stepDbl <= 0d : stepVal <= 0m))
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Step must be a positive non-zero numeric literal.");
               return null;
            }

            break;

         case EmailAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Email;
            boolArg1 = GetNamedBool(attr, "RequireTopLevelDomain", true);
            break;

         case UrlAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Url;
            intArg1 = attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is byte uk ? uk : 0;
            boolArg1 = GetNamedBool(attr, "DisallowLocalhost", false);
            boolArg2 = GetNamedBool(attr, "DisallowPrivateIp", false);
            boolArg3 = GetNamedBool(attr, "DisallowUserInfo", true);
            break;

         case IpAddressAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.IpAddress;
            intArg1 = attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is byte fam ? fam : 0;
            boolArg1 = GetNamedBool(attr, "DisallowLoopback", false);
            boolArg2 = GetNamedBool(attr, "DisallowPrivate", false);
            boolArg3 = GetNamedBool(attr, "DisallowMulticast", false);
            break;

         case HostnameAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Hostname;
            boolArg1 = GetNamedBool(attr, "RequireDot", false);
            break;

         case PhoneNumberAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.PhoneNumber;
            boolArg1 = GetNamedBool(attr, "RequireE164", true);
            break;

         case CreditCardAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.CreditCard;
            intArg1 = attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is byte net ? net : 0;
            boolArg1 = GetNamedBool(attr, "AllowSeparators", true);
            break;

         case IbanAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Iban;
            boolArg1 = GetNamedBool(attr, "AllowSpaces", true);
            break;

         case IsoCountryCodeAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.IsoCountryCode;
            boolArg1 = GetNamedBool(attr, "IgnoreCase", false);
            break;

         case IsoCurrencyCodeAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.IsoCurrencyCode;
            boolArg1 = GetNamedBool(attr, "IgnoreCase", false);
            break;

         case Bcp47LanguageAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Bcp47Language;
            break;

         case GuidFormatAttributeMetadata:
            if (category is not (ValueCategorySpec.String or ValueCategorySpec.Guid or ValueCategorySpec.TypeSafeIdGuid))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.GuidFormat;
            intArg1 = GetNamedInt(attr, "Version", 0);
            boolArg1 = GetNamedBool(attr, "DisallowEmpty", true);

            if (intArg1 < 0 || intArg1 > 8)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "UUID Version must be between 0 and 8.");
               return null;
            }

            break;

         case Base64AttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Base64;
            break;

         case Base64UrlAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Base64Url;
            break;

         case HexAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Hex;
            boolArg1 = GetNamedBool(attr, "RequireEvenLength", false);
            boolArg2 = GetNamedBool(attr, "AllowPrefix", false);
            break;

         case JsonStringAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.JsonString;
            boolArg1 = GetNamedBool(attr, "RequireObject", false);
            intArg1 = GetNamedInt(attr, "MaxDepth", 32);

            if (intArg1 <= 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "MaxDepth must be > 0.");
               return null;
            }

            break;

         case SlugAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Slug;
            boolArg1 = GetNamedBool(attr, "AllowUnderscore", false);
            break;

         case SemVerAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.SemVer;
            break;

         case AsciiAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Ascii;
            boolArg1 = GetNamedBool(attr, "PrintableOnly", false);
            break;

         case AlphaAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Alpha;
            boolArg1 = GetNamedBool(attr, "AllowUnicode", false);
            break;

         case AlphaNumericAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.AlphaNumeric;
            boolArg1 = GetNamedBool(attr, "AllowUnicode", false);
            break;

         case DigitsOnlyAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.DigitsOnly;
            break;

         case NoWhitespaceAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.NoWhitespace;
            break;

         case NoControlCharsAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.NoControlChars;
            boolArg1 = GetNamedBool(attr, "AllowTab", false);
            boolArg2 = GetNamedBool(attr, "AllowNewLines", false);
            break;

         case TrimmedAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Trimmed;
            break;

         case StartsWithAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.StartsWith;
            arg1 = attr.ConstructorArguments[0].Value as string ?? string.Empty;
            intArg1 = GetNamedInt(attr, "Comparison", (int)StringComparison.Ordinal);
            break;

         case EndsWithAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.EndsWith;
            arg1 = attr.ConstructorArguments[0].Value as string ?? string.Empty;
            intArg1 = GetNamedInt(attr, "Comparison", (int)StringComparison.Ordinal);
            break;

         case ContainsAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Contains;
            arg1 = attr.ConstructorArguments[0].Value as string ?? string.Empty;
            intArg1 = GetNamedInt(attr, "Comparison", (int)StringComparison.Ordinal);
            break;

         case DoesNotContainAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.DoesNotContain;
            arg1 = attr.ConstructorArguments[0].Value as string ?? string.Empty;
            intArg1 = GetNamedInt(attr, "Comparison", (int)StringComparison.Ordinal);
            break;

         case PatternAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Pattern;
            arg1 = attr.ConstructorArguments[0].Value as string;
            intArg1 = GetNamedInt(attr, "Options", (int)RegexOptions.CultureInvariant);
            intArg2 = GetNamedInt(attr, "TimeoutMilliseconds", 250);

            if (string.IsNullOrEmpty(arg1))
            {
               diagnostics.Add(DiagnosticIdInvalidRegexPattern, loc, memberSymbol.Name, "Pattern cannot be null or empty.");
               return null;
            }

            if (intArg2 <= 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRegexPattern, loc, memberSymbol.Name, "TimeoutMilliseconds must be > 0.");
               return null;
            }

            const int nonBacktrackingFlag = 1024;
            const int compiledFlag = (int)RegexOptions.Compiled;
            const int rightToLeftFlag = (int)RegexOptions.RightToLeft;
            const int ecmaScriptFlag = (int)RegexOptions.ECMAScript;

            if ((intArg1 & nonBacktrackingFlag) != 0
               && (intArg1 & (compiledFlag | rightToLeftFlag | ecmaScriptFlag)) != 0)
            {
               diagnostics.Add(
                  DiagnosticIdInvalidRegexPattern,
                  loc,
                  memberSymbol.Name,
                  "RegexOptions.NonBacktracking cannot be combined with Compiled, RightToLeft, or ECMAScript.");
               return null;
            }

            try
            {
               var parseFlags = (RegexOptions)(intArg1 & ~(compiledFlag | nonBacktrackingFlag));
               _ = new Regex(arg1!, parseFlags, TimeSpan.FromMilliseconds(intArg2));
            }
            catch (ArgumentException ex)
            {
               diagnostics.Add(DiagnosticIdInvalidRegexPattern, loc, memberSymbol.Name, ex.Message);
               return null;
            }

            break;

         case AllowedValuesAttributeMetadata:
         case DisallowedValuesAttributeMetadata:
            kind = string.Equals(meta, AllowedValuesAttributeMetadata, StringComparison.Ordinal)
               ? ValidationRuleKindSpec.AllowedValues
               : ValidationRuleKindSpec.DisallowedValues;
            boolArg1 = GetNamedBool(attr, "IgnoreCase", false);

            if (!TryExtractConstantSetValues(attr, unwrappedType, out values, out var invalidConstantError))
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, invalidConstantError);
               return null;
            }

            break;

         case ParsableAttributeMetadata:
            if (!RequireString(category, shortAttrName, memberSymbol, unwrappedType, loc, diagnostics))
            {
               return null;
            }

            kind = ValidationRuleKindSpec.Parsable;

            if (attr.ConstructorArguments.Length == 0 || attr.ConstructorArguments[0].Value is not INamedTypeSymbol parseTarget
               || parseTarget.IsUnboundGenericType || ContainsTypeParameter(parseTarget)
               || !IsParsableTypeAccessible(parseTarget, declaringType)
               || (!ImplementsSpanParsable(parseTarget) && !HasAttribute(parseTarget, TypeSafeIdAttributeMetadata)))
            {
               var name = attr.ConstructorArguments.Length > 0 ? attr.ConstructorArguments[0].Value?.ToString() ?? "null" : "null";
               diagnostics.Add(DiagnosticIdInvalidParsableType, loc, name, memberSymbol.Name);
               return null;
            }

            arg1 = parseTarget.ToDisplayString(FullyQualifiedFormat);
            arg2 = parseTarget.Name;
            break;

         case DefinedEnumAttributeMetadata:
            if (!IsEnumCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.DefinedEnum;
            boolArg1 = GetNamedBool(attr, "DisallowZero", false);
            break;

         case ValidTypeSafeIdAttributeMetadata:
            if (!IsTypeSafeIdCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ValidTypeSafeId;
            boolArg1 = GetNamedBool(attr, "RequirePositive", false);
            intArg1 = GetNamedInt(attr, "GuidVersion", 0);

            if (intArg1 < 0 || intArg1 > 8)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "GuidVersion must be between 0 and 8.");
               return null;
            }

            break;

         case InPastAttributeMetadata:
            if (!IsTemporalCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.InPast;
            intArg1 = GetNamedInt(attr, "ToleranceSeconds", 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "ToleranceSeconds must be >= 0.");
               return null;
            }

            break;

         case InFutureAttributeMetadata:
            if (!IsTemporalCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.InFuture;
            intArg1 = GetNamedInt(attr, "ToleranceSeconds", 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "ToleranceSeconds must be >= 0.");
               return null;
            }

            break;

         case WithinPastAttributeMetadata:
            if (category is not (ValueCategorySpec.DateTime or ValueCategorySpec.DateTimeOffset))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.WithinPast;
            longArg1 = GetCtorLong(attr, 0);

            if (longArg1 <= 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Seconds must be > 0.");
               return null;
            }

            break;

         case WithinFutureAttributeMetadata:
            if (category is not (ValueCategorySpec.DateTime or ValueCategorySpec.DateTimeOffset))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.WithinFuture;
            longArg1 = GetCtorLong(attr, 0);

            if (longArg1 <= 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Seconds must be > 0.");
               return null;
            }

            break;

         case MinAgeAttributeMetadata:
            if (!IsTemporalCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.MinAge;
            intArg1 = GetCtorInt(attr, 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Years must be >= 0.");
               return null;
            }

            break;

         case MaxAgeAttributeMetadata:
            if (!IsTemporalCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.MaxAge;
            intArg1 = GetCtorInt(attr, 0);

            if (intArg1 < 0)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Years must be >= 0.");
               return null;
            }

            break;

         case EqualToPropertyAttributeMetadata:
         case NotEqualToPropertyAttributeMetadata:
         case GreaterThanPropertyAttributeMetadata:
         case GreaterThanOrEqualToPropertyAttributeMetadata:
         case LessThanPropertyAttributeMetadata:
         case LessThanOrEqualToPropertyAttributeMetadata:
            kind = meta switch
            {
               EqualToPropertyAttributeMetadata => ValidationRuleKindSpec.EqualToProperty,
               NotEqualToPropertyAttributeMetadata => ValidationRuleKindSpec.NotEqualToProperty,
               GreaterThanPropertyAttributeMetadata => ValidationRuleKindSpec.GreaterThanProperty,
               GreaterThanOrEqualToPropertyAttributeMetadata => ValidationRuleKindSpec.GreaterThanOrEqualToProperty,
               LessThanPropertyAttributeMetadata => ValidationRuleKindSpec.LessThanProperty,
               _ => ValidationRuleKindSpec.LessThanOrEqualToProperty
            };

            targetPropName = attr.ConstructorArguments[0].Value as string;
            boolArg1 = GetNamedBool(attr, "IgnoreCase", false);

            if (string.IsNullOrEmpty(targetPropName) || !memberLookup.TryGetValue(targetPropName!, out var otherSym))
            {
               diagnostics.Add(DiagnosticIdTargetPropertyNotFound, loc, shortAttrName, memberSymbol.Name, targetPropName ?? string.Empty, declaringType.Name);
               return null;
            }

            var otherType = otherSym is IPropertySymbol op ? op.Type : ((IFieldSymbol)otherSym).Type;
            UnwrapMemberType(otherType, out targetPropWrapper, out targetPropNull, out var otherUnwrapped, out _);
            ClassifyValueType(otherUnwrapped, out targetPropCat, out _, out _, out _, out _, out _, out _);

            var isOrdering = kind is ValidationRuleKindSpec.GreaterThanProperty or ValidationRuleKindSpec.GreaterThanOrEqualToProperty
               or ValidationRuleKindSpec.LessThanProperty or ValidationRuleKindSpec.LessThanOrEqualToProperty;

            if (!AreCrossFieldTypesCompatible(unwrappedType, category, otherUnwrapped, targetPropCat, isOrdering))
            {
               diagnostics.Add(DiagnosticIdTargetPropertyNotFound, loc, shortAttrName, memberSymbol.Name, targetPropName!, declaringType.Name);
               return null;
            }

            break;

         case RequiredIfAttributeMetadata:
         case RequiredUnlessAttributeMetadata:
         case ProhibitedIfAttributeMetadata:
            kind = meta switch
            {
               RequiredIfAttributeMetadata => ValidationRuleKindSpec.RequiredIf,
               RequiredUnlessAttributeMetadata => ValidationRuleKindSpec.RequiredUnless,
               _ => ValidationRuleKindSpec.ProhibitedIf
            };

            targetPropName = attr.ConstructorArguments[0].Value as string;
            boolArg1 = GetNamedBool(attr, "AllowWhitespace", false);

            if (string.IsNullOrEmpty(targetPropName) || !memberLookup.TryGetValue(targetPropName!, out var condSym))
            {
               diagnostics.Add(DiagnosticIdTargetPropertyNotFound, loc, shortAttrName, memberSymbol.Name, targetPropName ?? string.Empty, declaringType.Name);
               return null;
            }

            var condType = condSym is IPropertySymbol cp ? cp.Type : ((IFieldSymbol)condSym).Type;
            UnwrapMemberType(condType, out targetPropWrapper, out targetPropNull, out var condUnwrapped, out _);
            ClassifyValueType(condUnwrapped, out targetPropCat, out _, out _, out _, out _, out _, out _);

            var expectedArg = attr.ConstructorArguments.Length > 1 ? attr.ConstructorArguments[1] : default;

            if (expectedArg.IsNull && targetPropCat == ValueCategorySpec.Boolean)
            {
               arg1 = "true";
               boolArg2 = false;
            }
            else if (expectedArg.IsNull)
            {
               arg1 = "null";
               boolArg2 = true;
            }
            else
            {
               arg1 = FormatConstantExpression(expectedArg, condUnwrapped);

               if (arg1 is null)
               {
                  diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, $"Expected value is not compatible with '{condUnwrapped.ToDisplayString()}'.");
                  return null;
               }

               boolArg2 = false;
            }

            break;

         case ValidateNestedAttributeMetadata:
            kind = ValidationRuleKindSpec.ValidateNested;

            if (!isValidatableNested)
            {
               diagnostics.Add(DiagnosticIdNestedNotValidatable, loc, memberSymbol.Name, shortAttrName, unwrappedType.ToDisplayString());
               return null;
            }

            break;

         case ValidateEachAttributeMetadata:
            if (!IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ValidateEach;
            boolArg1 = GetNamedBool(attr, "DisallowNullItems", false);

            if (!elemIsValidatable && !boolArg1)
            {
               diagnostics.Add(DiagnosticIdNestedNotValidatable, loc, memberSymbol.Name, shortAttrName, elemType?.ToDisplayString() ?? "unknown");
            }

            break;

         case UniqueItemsAttributeMetadata:
            if (!IsCollectionCategory(category) || category == ValueCategorySpec.Dictionary)
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.UniqueItems;
            arg1 = GetNamedString(attr, "KeyProperty");
            boolArg1 = GetNamedBool(attr, "IgnoreCase", false);

            if (!string.IsNullOrEmpty(arg1))
            {
               if (elemType is null || !TryFindMemberType(elemType, arg1!, declaringType, out var keyPropType))
               {
                  diagnostics.Add(DiagnosticIdUniqueKeyPropertyNotFound, loc, arg1!, memberSymbol.Name, elemType?.ToDisplayString() ?? "unknown");
                  return null;
               }

               arg2 = keyPropType.ToDisplayString(FullyQualifiedFormat);
               boolArg2 = keyPropType.SpecialType == SpecialType.System_String;
            }
            else
            {
               boolArg2 = elemCategory == ValueCategorySpec.String;
            }

            break;

         case ItemNotNullAttributeMetadata:
            if (!IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemNotNull;
            break;

         case ItemNotEmptyAttributeMetadata:
            if (!IsCollectionCategory(category))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemNotEmpty;
            boolArg1 = GetNamedBool(attr, "AllowWhitespace", false);
            break;

         case ItemLengthAttributeMetadata:
            if (!IsCollectionCategory(category) || elemCategory != ValueCategorySpec.String)
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemLength;
            intArg1 = GetCtorInt(attr, 0);
            intArg2 = GetCtorInt(attr, 1);
            longArg1 = GetNamedByte(attr, "Mode", 0);

            if (intArg1 < 0 || intArg2 < intArg1)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Min must be >= 0 and Max must be >= Min.");
               return null;
            }

            break;

         case ItemRangeAttributeMetadata:
            if (!IsCollectionCategory(category) || !IsOrderedComparableCategory(elemCategory))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemRange;
            arg1 = FormatBoundArg(attr.ConstructorArguments[0]);
            arg2 = FormatBoundArg(attr.ConstructorArguments[1]);
            UnwrapNullableOnly(elemType!, out _, out var unwrappedRangeElem);

            if (!ValidateBoundLiteral(arg1, unwrappedRangeElem, elemCategory, out var iMin, out var iMinDbl, out var itemIsFloat)
               || !ValidateBoundLiteral(arg2, unwrappedRangeElem, elemCategory, out var iMax, out var iMaxDbl, out _))
            {
               diagnostics.Add(DiagnosticIdInvalidBoundLiteral, loc, arg1 + " / " + arg2, shortAttrName, memberSymbol.Name, unwrappedRangeElem.ToDisplayString());
               return null;
            }

            if (itemIsFloat ? (iMinDbl > iMaxDbl) : (iMin > iMax))
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "Min bound cannot exceed Max bound.");
               return null;
            }

            break;

         case ItemEmailAttributeMetadata:
            if (!IsCollectionCategory(category) || elemCategory != ValueCategorySpec.String)
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemEmail;
            boolArg1 = GetNamedBool(attr, "RequireTopLevelDomain", true);
            break;

         case ItemDefinedEnumAttributeMetadata:
            if (!IsCollectionCategory(category) || !IsEnumCategory(elemCategory))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemDefinedEnum;
            boolArg1 = GetNamedBool(attr, "DisallowZero", false);
            break;

         case ItemValidTypeSafeIdAttributeMetadata:
            if (!IsCollectionCategory(category) || !IsTypeSafeIdCategory(elemCategory))
            {
               diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
               return null;
            }

            kind = ValidationRuleKindSpec.ItemValidTypeSafeId;
            boolArg1 = GetNamedBool(attr, "RequirePositive", false);
            intArg1 = GetNamedInt(attr, "GuidVersion", 0);

            if (intArg1 < 0 || intArg1 > 8)
            {
               diagnostics.Add(DiagnosticIdInvalidRuleConfig, loc, shortAttrName, memberSymbol.Name, "GuidVersion must be between 0 and 8.");
               return null;
            }

            break;

         default:
            return null;
      }

      return new ValidationRuleSpec(
         Kind: kind,
         Code: code,
         Message: message,
         Severity: severity,
         RuleSet: ruleSet,
         WhenCondition: whenCond,
         UnlessCondition: unlessCond,
         Arg1: arg1,
         Arg2: arg2,
         IntArg1: intArg1,
         IntArg2: intArg2,
         LongArg1: longArg1,
         BoolArg1: boolArg1,
         BoolArg2: boolArg2,
         BoolArg3: boolArg3,
         TargetPropertyName: targetPropName,
         TargetPropertyCategory: targetPropCat,
         TargetPropertyWrapper: targetPropWrapper,
         TargetPropertyNullable: targetPropNull,
         Values: new SequenceArray<string>(values));
   }

   private static CrossFieldGroupSpec[] AnalyzeCrossFieldGroups(
      INamedTypeSymbol typeSymbol,
      Dictionary<string, IParameterSymbol> primaryCtorParams,
      Dictionary<string, ISymbol> memberLookup,
      bool useJsonPropertyNames,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics,
      CancellationToken ct)
   {
      var list = new List<CrossFieldGroupSpec>();
      var attrs = typeSymbol.GetAttributes();

      for (var i = 0; i < attrs.Length; i++)
      {
         ct.ThrowIfCancellationRequested();
         var attr = attrs[i];

         if (attr.AttributeClass is null)
         {
            continue;
         }

         var meta = GetMetadataName(attr.AttributeClass);
         CrossFieldGroupKindSpec kind;
         string shortName;

         if (string.Equals(meta, MutuallyExclusiveAttributeMetadata, StringComparison.Ordinal))
         {
            kind = CrossFieldGroupKindSpec.MutuallyExclusive;
            shortName = "MutuallyExclusive";
         }
         else if (string.Equals(meta, AtLeastOneRequiredAttributeMetadata, StringComparison.Ordinal))
         {
            kind = CrossFieldGroupKindSpec.AtLeastOneRequired;
            shortName = "AtLeastOneRequired";
         }
         else if (string.Equals(meta, AllOrNoneAttributeMetadata, StringComparison.Ordinal))
         {
            kind = CrossFieldGroupKindSpec.AllOrNone;
            shortName = "AllOrNone";
         }
         else
         {
            continue;
         }

         var loc = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? typeSymbol.Locations.FirstOrDefault();

         ExtractCommonRuleArgs(
            typeSymbol,
            typeSymbol.Name,
            shortName,
            attr,
            loc,
            diagnostics,
            out var code,
            out var message,
            out var severity,
            out var ruleSet,
            out var whenCond,
            out var unlessCond);

         if (attr.ConstructorArguments.Length == 0
            || attr.ConstructorArguments[0].Kind != TypedConstantKind.Array
            || attr.ConstructorArguments[0].IsNull)
         {
            diagnostics.Add(DiagnosticIdInvalidCrossFieldGroup, loc, shortName, typeSymbol.Name, "No properties provided.");
            continue;
         }

         var propArgs = attr.ConstructorArguments[0].Values;

         if (propArgs.IsDefaultOrEmpty || propArgs.Length < 2)
         {
            diagnostics.Add(DiagnosticIdInvalidCrossFieldGroup, loc, shortName, typeSymbol.Name, "Specify at least 2 property names.");
            continue;
         }

         var refs = new List<CrossFieldMemberRefSpec>(propArgs.Length);
         var seenNames = new HashSet<string>(StringComparer.Ordinal);
         var valid = true;

         for (var j = 0; j < propArgs.Length; j++)
         {
            var propName = propArgs[j].Value as string;

            if (string.IsNullOrEmpty(propName) || !memberLookup.TryGetValue(propName!, out var sym))
            {
               diagnostics.Add(DiagnosticIdInvalidCrossFieldGroup, loc, shortName, typeSymbol.Name, $"Property '{propName}' was not found.");
               valid = false;
               break;
            }

            if (!seenNames.Add(sym.Name))
            {
               diagnostics.Add(DiagnosticIdInvalidCrossFieldGroup, loc, shortName, typeSymbol.Name, $"Duplicate property '{sym.Name}'.");
               valid = false;
               break;
            }

            var symType = sym is IPropertySymbol ps ? ps.Type : ((IFieldSymbol)sym).Type;
            var symAttrs = CollectMergedAttributes(sym, primaryCtorParams);
            var symDisplayName = ResolveDisplayName(sym.Name, symAttrs, useJsonPropertyNames);
            UnwrapMemberType(symType, out var wk, out var nk, out var uw, out _);
            ClassifyValueType(uw, out var vc, out _, out _, out _, out _, out _, out _);
            refs.Add(new CrossFieldMemberRefSpec(sym.Name, symDisplayName, wk, nk, vc));
         }

         if (valid)
         {
            list.Add(new CrossFieldGroupSpec(
               kind,
               new SequenceArray<CrossFieldMemberRefSpec>(refs.ToArray()),
               code,
               message,
               severity,
               ruleSet,
               whenCond,
               unlessCond));
         }
      }

      return list.ToArray();
   }

   private static CustomRuleMethodSpec[] AnalyzeTypeCustomRules(
      INamedTypeSymbol typeSymbol,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics,
      CancellationToken ct)
   {
      var list = new List<CustomRuleMethodSpec>();
      var attrs = typeSymbol.GetAttributes();

      for (var i = 0; i < attrs.Length; i++)
      {
         ct.ThrowIfCancellationRequested();
         var attr = attrs[i];

         if (!HasMetadataName(attr.AttributeClass, CustomRuleAttributeMetadata))
         {
            continue;
         }

         var spec = AnalyzeCustomRuleAttribute(typeSymbol, null, string.Empty, null, attr, diagnostics);

         if (spec.HasValue)
         {
            list.Add(spec.Value);
         }
      }

      return list.ToArray();
   }

   private static CustomRuleMethodSpec? AnalyzeCustomRuleAttribute(
      INamedTypeSymbol declaringType,
      ISymbol? memberSymbol,
      string displayName,
      ITypeSymbol? memberUnwrappedType,
      AttributeData attr,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics)
   {
      var loc = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? memberSymbol?.Locations.FirstOrDefault() ?? declaringType.Locations.FirstOrDefault();
      var methodName = attr.ConstructorArguments.Length > 0 ? attr.ConstructorArguments[0].Value as string : null;

      if (string.IsNullOrWhiteSpace(methodName))
      {
         diagnostics.Add(DiagnosticIdInvalidCustomRuleMethod, loc, methodName ?? string.Empty, declaringType.Name);
         return null;
      }

      ExtractCommonRuleArgs(
         declaringType,
         memberSymbol?.Name ?? declaringType.Name,
         "CustomRule",
         attr,
         loc,
         diagnostics,
         out var code,
         out var message,
         out var severity,
         out var ruleSet,
         out var whenCond,
         out var unlessCond);

      var method = FindCustomRuleMethod(declaringType, methodName!, memberUnwrappedType, out var methodKind);

      if (method is null)
      {
         diagnostics.Add(DiagnosticIdInvalidCustomRuleMethod, loc, methodName!, declaringType.Name);
         return null;
      }

      return new CustomRuleMethodSpec(
         MethodName: method.Name,
         PropertyName: memberSymbol?.Name ?? string.Empty,
         DisplayName: displayName,
         Kind: methodKind,
         IsStatic: method.IsStatic,
         Code: code,
         Message: message,
         Severity: severity,
         RuleSet: ruleSet,
         WhenCondition: whenCond,
         UnlessCondition: unlessCond);
   }

   private static IMethodSymbol? FindCustomRuleMethod(
      INamedTypeSymbol typeSymbol,
      string methodName,
      ITypeSymbol? memberUnwrappedType,
      out CustomMethodKindSpec kind)
   {
      var current = typeSymbol;

      while (current is not null && current.SpecialType == SpecialType.None)
      {
         var members = current.GetMembers(methodName);

         for (var i = 0; i < members.Length; i++)
         {
            if (members[i] is not IMethodSymbol method
               || method.TypeParameters.Length > 0
               || !IsMemberAccessibleFrom(method, typeSymbol))
            {
               continue;
            }

            if (method.ReturnsVoid
               && method.Parameters.Length == 1
               && method.Parameters[0].RefKind == RefKind.Ref
               && method.Parameters[0].Type is INamedTypeSymbol paramType
               && HasMetadataName(paramType, ValidationContextMetadata))
            {
               kind = CustomMethodKindSpec.ContextVoid;
               return method;
            }

            if (method.ReturnType.SpecialType == SpecialType.System_Boolean && method.Parameters.Length == 0)
            {
               kind = CustomMethodKindSpec.BoolParameterless;
               return method;
            }

            if (memberUnwrappedType is not null
               && method.ReturnType.SpecialType == SpecialType.System_Boolean
               && method.Parameters.Length == 1
               && method.Parameters[0].RefKind is RefKind.None or RefKind.In
               && SymbolEqualityComparer.Default.Equals(
                  method.Parameters[0].Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated),
                  memberUnwrappedType.WithNullableAnnotation(NullableAnnotation.NotAnnotated)))
            {
               kind = CustomMethodKindSpec.BoolWithValue;
               return method;
            }
         }

         current = current.BaseType;
      }

      kind = CustomMethodKindSpec.ContextVoid;
      return null;
   }

   private static void ExtractCommonRuleArgs(
      INamedTypeSymbol declaringType,
      string targetName,
      string ruleName,
      AttributeData attr,
      Location? location,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics,
      out string? code,
      out string? message,
      out byte severity,
      out string? ruleSet,
      out ConditionMemberSpec whenCondition,
      out ConditionMemberSpec unlessCondition)
   {
      code = GetNamedString(attr, "Code");
      message = GetNamedString(attr, "Message");
      severity = GetNamedByte(attr, "Severity", 0);
      ruleSet = GetNamedString(attr, "RuleSet");
      var whenName = GetNamedString(attr, "When");
      var unlessName = GetNamedString(attr, "Unless");

      whenCondition = ResolveConditionMember(declaringType, whenName, ruleName, targetName, location, diagnostics);
      unlessCondition = ResolveConditionMember(declaringType, unlessName, ruleName, targetName, location, diagnostics);
   }

   private static ConditionMemberSpec ResolveConditionMember(
      INamedTypeSymbol declaringType,
      string? memberName,
      string ruleName,
      string targetName,
      Location? location,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics)
   {
      if (string.IsNullOrWhiteSpace(memberName))
      {
         return default;
      }

      var current = declaringType;

      while (current is not null && current.SpecialType == SpecialType.None)
      {
         var members = current.GetMembers(memberName!);

         for (var i = 0; i < members.Length; i++)
         {
            var m = members[i];

            if (m is IPropertySymbol { GetMethod: not null, Type.SpecialType: SpecialType.System_Boolean } prop)
            {
               if (!IsMemberAccessibleFrom(prop, declaringType) || !IsMemberAccessibleFrom(prop.GetMethod, declaringType))
               {
                  continue;
               }

               return new ConditionMemberSpec(true, prop.Name, IsMethod: false, IsStatic: prop.IsStatic);
            }

            if (m is IFieldSymbol { Type.SpecialType: SpecialType.System_Boolean } field)
            {
               if (!IsMemberAccessibleFrom(field, declaringType))
               {
                  continue;
               }

               return new ConditionMemberSpec(true, field.Name, IsMethod: false, IsStatic: field.IsStatic);
            }

            if (m is IMethodSymbol { Parameters.Length: 0, TypeParameters.Length: 0, ReturnType.SpecialType: SpecialType.System_Boolean } method)
            {
               if (!IsMemberAccessibleFrom(method, declaringType))
               {
                  continue;
               }

               return new ConditionMemberSpec(true, method.Name, IsMethod: true, IsStatic: method.IsStatic);
            }
         }

         current = current.BaseType;
      }

      diagnostics.Add(DiagnosticIdInvalidConditionMember, location, memberName!, ruleName, targetName);
      return default;
   }

   private static bool RequireString(
      ValueCategorySpec category,
      string shortAttrName,
      ISymbol memberSymbol,
      ITypeSymbol unwrappedType,
      Location? loc,
      DiagnosticBuilder<ValidatedTypeSpec> diagnostics)
   {
      if (category == ValueCategorySpec.String)
      {
         return true;
      }

      diagnostics.Add(DiagnosticIdInapplicableRule, loc, shortAttrName, memberSymbol.Name, unwrappedType.ToDisplayString());
      return false;
   }

   private static bool IsParsableTypeAccessible(INamedTypeSymbol target, INamedTypeSymbol accessingType)
   {
      if (target.TypeKind == TypeKind.Error)
      {
         return false;
      }

      var current = target;

      while (current is not null)
      {
         if (current.TypeKind == TypeKind.Error || current.IsFileLocal)
         {
            return false;
         }

         if (current.DeclaredAccessibility == Accessibility.Private
            && (current.ContainingType is null || !IsEnclosingOrSameType(current.ContainingType, accessingType)))
         {
            return false;
         }

         for (var i = 0; i < current.TypeArguments.Length; i++)
         {
            if (current.TypeArguments[i] is INamedTypeSymbol argNamed && !IsParsableTypeAccessible(argNamed, accessingType))
            {
               return false;
            }
         }

         current = current.ContainingType;
      }

      return true;
   }

   private static bool IsEnclosingOrSameType(INamedTypeSymbol candidateContainer, INamedTypeSymbol accessingType)
   {
      var current = accessingType;

      while (current is not null)
      {
         if (SymbolEqualityComparer.Default.Equals(current, candidateContainer))
         {
            return true;
         }

         current = current.ContainingType;
      }

      return false;
   }

   private static bool ImplementsSpanParsable(INamedTypeSymbol symbol)
   {
      var ifaces = symbol.AllInterfaces;

      for (var i = 0; i < ifaces.Length; i++)
      {
         var iface = ifaces[i];

         if (iface.TypeArguments.Length == 1
            && HasMetadataName(iface.OriginalDefinition, SpanParsableInterfaceMetadata)
            && SymbolEqualityComparer.Default.Equals(iface.TypeArguments[0], symbol))
         {
            return true;
         }
      }

      return false;
   }

   private static bool TryFindMemberType(
      ITypeSymbol type,
      string memberName,
      INamedTypeSymbol accessingType,
      out ITypeSymbol memberType)
   {
      UnwrapNullableOnly(type, out _, out var unwrapped);

      if (unwrapped is INamedTypeSymbol named)
      {
         var current = named;

         while (current is not null && current.SpecialType == SpecialType.None)
         {
            if (TryFindAccessibleInstanceMember(current, memberName, accessingType, out memberType))
            {
               return true;
            }

            current = current.BaseType;
         }

         if (named.TypeKind == TypeKind.Interface)
         {
            var ifaces = named.AllInterfaces;

            for (var i = 0; i < ifaces.Length; i++)
            {
               if (TryFindAccessibleInstanceMember(ifaces[i], memberName, accessingType, out memberType))
               {
                  return true;
               }
            }
         }
      }

      memberType = null!;
      return false;
   }

   private static bool TryFindAccessibleInstanceMember(
      INamedTypeSymbol owner,
      string memberName,
      INamedTypeSymbol accessingType,
      out ITypeSymbol memberType)
   {
      var members = owner.GetMembers(memberName);

      for (var i = 0; i < members.Length; i++)
      {
         if (members[i] is IPropertySymbol { IsStatic: false, IsIndexer: false, GetMethod: not null, ExplicitInterfaceImplementations.Length: 0 } p
            && IsExternalMemberAccessible(p, accessingType)
            && IsExternalMemberAccessible(p.GetMethod, accessingType))
         {
            memberType = p.Type;
            return true;
         }

         if (members[i] is IFieldSymbol { IsStatic: false, AssociatedSymbol: null } f
            && IsExternalMemberAccessible(f, accessingType))
         {
            memberType = f.Type;
            return true;
         }
      }

      memberType = null!;
      return false;
   }

   private static bool IsExternalMemberAccessible(ISymbol member, INamedTypeSymbol accessingType)
   {
      if (member.DeclaredAccessibility == Accessibility.Public)
      {
         return true;
      }

      if (SymbolEqualityComparer.Default.Equals(member.ContainingType, accessingType)
         || (member.ContainingType is not null && IsEnclosingOrSameType(member.ContainingType, accessingType)))
      {
         return true;
      }

      var sameOrFriendAssembly = SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, accessingType.ContainingAssembly)
         || member.ContainingAssembly.GivesAccessTo(accessingType.ContainingAssembly);

      if (member.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedOrInternal)
      {
         return sameOrFriendAssembly;
      }

      return false;
   }

   private static string FormatBoundArg(TypedConstant constant)
   {
      return constant.Value switch
      {
         string s => s,
         long l => l.ToString(CultureInfo.InvariantCulture),
         int i => i.ToString(CultureInfo.InvariantCulture),
         double d => d.ToString("R", CultureInfo.InvariantCulture),
         float f => f.ToString("R", CultureInfo.InvariantCulture),
         decimal m => m.ToString(CultureInfo.InvariantCulture),
         _ => constant.Value?.ToString() ?? string.Empty
      };
   }

   private static bool ValidateBoundLiteral(
      string literal,
      ITypeSymbol type,
      ValueCategorySpec category,
      out decimal comparableValue,
      out double comparableDouble,
      out bool isFloating)
   {
      comparableValue = 0m;
      comparableDouble = 0d;
      isFloating = false;

      if (string.IsNullOrWhiteSpace(literal) || literal.Length != literal.Trim().Length)
      {
         return false;
      }

      switch (category)
      {
         case ValueCategorySpec.SignedInt:
         case ValueCategorySpec.TypeSafeIdSigned:
         {
            var effectiveType = ResolveEffectiveNumericType(type);

            if (effectiveType.SpecialType == SpecialType.System_SByte)
            {
               if (sbyte.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var sb))
               {
                  comparableValue = sb;
                  return true;
               }

               return false;
            }

            if (effectiveType.SpecialType == SpecialType.System_Int16)
            {
               if (short.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var sh))
               {
                  comparableValue = sh;
                  return true;
               }

               return false;
            }

            if (effectiveType.SpecialType == SpecialType.System_Int32)
            {
               if (int.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var iv))
               {
                  comparableValue = iv;
                  return true;
               }

               return false;
            }

            if (long.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var l))
            {
               comparableValue = l;
               return true;
            }

            return false;
         }

         case ValueCategorySpec.UnsignedInt:
         case ValueCategorySpec.TypeSafeIdUnsigned:
         {
            var effectiveType = ResolveEffectiveNumericType(type);

            if (effectiveType.SpecialType == SpecialType.System_Byte)
            {
               if (byte.TryParse(literal, NumberStyles.None, CultureInfo.InvariantCulture, out var by))
               {
                  comparableValue = by;
                  return true;
               }

               return false;
            }

            if (effectiveType.SpecialType == SpecialType.System_UInt16)
            {
               if (ushort.TryParse(literal, NumberStyles.None, CultureInfo.InvariantCulture, out var ush))
               {
                  comparableValue = ush;
                  return true;
               }

               return false;
            }

            if (effectiveType.SpecialType == SpecialType.System_UInt32)
            {
               if (uint.TryParse(literal, NumberStyles.None, CultureInfo.InvariantCulture, out var ui))
               {
                  comparableValue = ui;
                  return true;
               }

               return false;
            }

            if (ulong.TryParse(literal, NumberStyles.None, CultureInfo.InvariantCulture, out var ul))
            {
               comparableValue = ul;
               return true;
            }

            return false;
         }

         case ValueCategorySpec.Decimal:
            return decimal.TryParse(literal, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out comparableValue);

         case ValueCategorySpec.Float:
            isFloating = true;

            if (float.TryParse(
                  literal,
                  NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                  CultureInfo.InvariantCulture,
                  out var fl)
               && !float.IsNaN(fl)
               && !float.IsInfinity(fl))
            {
               comparableDouble = fl;
               return true;
            }

            return false;

         case ValueCategorySpec.Half:
            isFloating = true;

            if (double.TryParse(
                  literal,
                  NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                  CultureInfo.InvariantCulture,
                  out var halfVal)
               && !double.IsNaN(halfVal)
               && !double.IsInfinity(halfVal)
               && halfVal >= -65504.0
               && halfVal <= 65504.0)
            {
               comparableDouble = halfVal;
               return true;
            }

            return false;

         case ValueCategorySpec.Double:
            isFloating = true;

            if (double.TryParse(
                  literal,
                  NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                  CultureInfo.InvariantCulture,
                  out var d)
               && !double.IsNaN(d)
               && !double.IsInfinity(d))
            {
               comparableDouble = d;
               return true;
            }

            return false;

         case ValueCategorySpec.DateTime:
            if (DateTime.TryParse(literal, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            {
               comparableValue = dt.Ticks;
               return true;
            }

            return false;

         case ValueCategorySpec.DateTimeOffset:
            if (DateTimeOffset.TryParse(literal, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto))
            {
               comparableValue = dto.UtcTicks;
               return true;
            }

            return false;

         case ValueCategorySpec.DateOnly:
            if (DateTime.TryParseExact(literal, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dOnly))
            {
               comparableValue = dOnly.Ticks;
               return true;
            }

            return false;

         case ValueCategorySpec.TimeOnly:
            if (TimeSpan.TryParse(literal, CultureInfo.InvariantCulture, out var tOnly) && tOnly >= TimeSpan.Zero && tOnly < TimeSpan.FromDays(1))
            {
               comparableValue = tOnly.Ticks;
               return true;
            }

            return false;

         case ValueCategorySpec.TimeSpan:
            if (TimeSpan.TryParse(literal, CultureInfo.InvariantCulture, out var ts))
            {
               comparableValue = ts.Ticks;
               return true;
            }

            return false;

         default:
            return false;
      }
   }

   private static ITypeSymbol ResolveEffectiveNumericType(ITypeSymbol type)
   {
      if (type is INamedTypeSymbol named && TryResolveTypeSafeIdUnderlying(named, out var underlying))
      {
         return underlying;
      }

      return type;
   }

   private static bool AreCrossFieldTypesCompatible(
      ITypeSymbol leftUnwrapped,
      ValueCategorySpec leftCat,
      ITypeSymbol rightUnwrapped,
      ValueCategorySpec rightCat,
      bool isOrdering)
   {
      var leftClean = leftUnwrapped.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
      var rightClean = rightUnwrapped.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

      if (!isOrdering)
      {
         return SymbolEqualityComparer.Default.Equals(leftClean, rightClean);
      }

      if (!IsOrderedComparableCategory(leftCat) || !IsOrderedComparableCategory(rightCat))
      {
         return false;
      }

      var leftEff = ResolveEffectiveNumericType(leftClean);
      var rightEff = ResolveEffectiveNumericType(rightClean);

      if (SymbolEqualityComparer.Default.Equals(leftEff, rightEff))
      {
         return true;
      }

      if (!IsNumericCategory(leftCat) || !IsNumericCategory(rightCat))
      {
         return false;
      }

      var leftIsHalf = leftCat == ValueCategorySpec.Half;
      var rightIsHalf = rightCat == ValueCategorySpec.Half;

      if (leftIsHalf || rightIsHalf)
      {
         return leftIsHalf && rightIsHalf;
      }

      var leftIsDec = leftCat == ValueCategorySpec.Decimal;
      var rightIsDec = rightCat == ValueCategorySpec.Decimal;

      if (leftIsDec || rightIsDec)
      {
         var otherCat = leftIsDec ? rightCat : leftCat;
         return otherCat is ValueCategorySpec.Decimal or ValueCategorySpec.SignedInt or ValueCategorySpec.UnsignedInt
            or ValueCategorySpec.TypeSafeIdSigned or ValueCategorySpec.TypeSafeIdUnsigned;
      }

      if ((leftEff.SpecialType == SpecialType.System_UInt64 && IsSignedIntegral(rightEff))
         || (rightEff.SpecialType == SpecialType.System_UInt64 && IsSignedIntegral(leftEff)))
      {
         return false;
      }

      return true;
   }

   private static bool IsSignedIntegral(ITypeSymbol type)
      => type.SpecialType is SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_Int32 or SpecialType.System_Int64;

   private static bool TryExtractConstantSetValues(
      AttributeData attr,
      ITypeSymbol unwrappedType,
      out string[] values,
      out string errorMessage)
   {
      values = [];
      errorMessage = "At least one value must be provided.";

      if (attr.ConstructorArguments.Length == 0
         || attr.ConstructorArguments[0].Kind != TypedConstantKind.Array
         || attr.ConstructorArguments[0].IsNull)
      {
         return false;
      }

      var raw = attr.ConstructorArguments[0].Values;

      if (raw.IsDefaultOrEmpty)
      {
         return false;
      }

      var result = new List<string>(raw.Length);

      for (var i = 0; i < raw.Length; i++)
      {
         var expr = FormatConstantExpression(raw[i], unwrappedType);

         if (expr is null)
         {
            errorMessage = $"Constant value '{raw[i].Value ?? "null"}' is not compatible with '{unwrappedType.ToDisplayString()}'.";
            return false;
         }

         result.Add(expr);
      }

      values = result.ToArray();
      return true;
   }

   private static string? FormatConstantExpression(TypedConstant constant, ITypeSymbol targetType)
   {
      if (constant.IsNull)
      {
         return targetType.IsValueType ? null : "null";
      }

      if (targetType.TypeKind == TypeKind.Enum)
      {
         try
         {
            var enumUnderlying = (targetType as INamedTypeSymbol)?.EnumUnderlyingType;
            var formatted = enumUnderlying?.SpecialType == SpecialType.System_UInt64
               ? Convert.ToUInt64(constant.Value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "UL"
               : Convert.ToInt64(constant.Value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

            return $"({targetType.ToDisplayString(FullyQualifiedFormat)})({formatted})";
         }
         catch (Exception)
         {
            return null;
         }
      }

      var raw = constant.Value;

      if (raw is null)
      {
         return targetType.IsValueType ? null : "null";
      }

      if (targetType.SpecialType == SpecialType.System_String)
      {
         return raw is string s ? $"\"{EscapeString(s)}\"" : null;
      }

      if (targetType.SpecialType == SpecialType.System_Char)
      {
         return raw is char c ? $"'{EscapeChar(c)}'" : null;
      }

      if (targetType.SpecialType == SpecialType.System_Boolean)
      {
         return raw is bool b ? (b ? "true" : "false") : null;
      }

      if (raw is not (byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal))
      {
         return null;
      }

      if (targetType is INamedTypeSymbol namedHalf
         && string.Equals(GetMetadataName(namedHalf), "System.Half", StringComparison.Ordinal))
      {
         try
         {
            var d = Convert.ToDouble(raw, CultureInfo.InvariantCulture);

            if (double.IsNaN(d) || double.IsInfinity(d) || d < -65504.0 || d > 65504.0)
            {
               return null;
            }

            return $"(global::System.Half)({d.ToString("R", CultureInfo.InvariantCulture)}D)";
         }
         catch (Exception)
         {
            return null;
         }
      }

      try
      {
         switch (targetType.SpecialType)
         {
            case SpecialType.System_Byte:
               return $"(byte)({Convert.ToByte(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)})";
            case SpecialType.System_SByte:
               return $"(sbyte)({Convert.ToSByte(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)})";
            case SpecialType.System_Int16:
               return $"(short)({Convert.ToInt16(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)})";
            case SpecialType.System_UInt16:
               return $"(ushort)({Convert.ToUInt16(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)})";
            case SpecialType.System_Int32:
               return Convert.ToInt32(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            case SpecialType.System_UInt32:
               return Convert.ToUInt32(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "U";
            case SpecialType.System_Int64:
               return Convert.ToInt64(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "L";
            case SpecialType.System_UInt64:
               return Convert.ToUInt64(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "UL";
            case SpecialType.System_Single:
            {
               var f = Convert.ToSingle(raw, CultureInfo.InvariantCulture);
               return float.IsNaN(f) || float.IsInfinity(f) ? null : f.ToString("R", CultureInfo.InvariantCulture) + "F";
            }
            case SpecialType.System_Double:
            {
               var d = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
               return double.IsNaN(d) || double.IsInfinity(d) ? null : d.ToString("R", CultureInfo.InvariantCulture) + "D";
            }
            case SpecialType.System_Decimal:
               return Convert.ToDecimal(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "M";
            default:
               return null;
         }
      }
      catch (Exception)
      {
         return null;
      }
   }

   private static string EscapeChar(char c)
      => c switch
      {
         '\\' => "\\\\",
         '\'' => "\\'",
         '\0' => "\\0",
         '\r' => "\\r",
         '\n' => "\\n",
         '\t' => "\\t",
         '\u0085' => "\\u0085",
         '\u2028' => "\\u2028",
         '\u2029' => "\\u2029",
         _ => c.ToString()
      };

   private static int GetCtorInt(AttributeData attr, int index)
      => index < attr.ConstructorArguments.Length && attr.ConstructorArguments[index].Value is int v ? v : 0;

   private static long GetCtorLong(AttributeData attr, int index)
   {
      if (index >= attr.ConstructorArguments.Length)
      {
         return 0L;
      }

      return attr.ConstructorArguments[index].Value switch
      {
         long l => l,
         int i => i,
         short s => s,
         sbyte sb => sb,
         uint ui => ui,
         ushort us => us,
         byte b => b,
         _ => 0L
      };
   }

   private static string? GetNamedString(AttributeData attr, string name)
   {
      for (var i = 0; i < attr.NamedArguments.Length; i++)
      {
         if (string.Equals(attr.NamedArguments[i].Key, name, StringComparison.Ordinal))
         {
            return attr.NamedArguments[i].Value.Value as string;
         }
      }

      return null;
   }

   private static bool GetNamedBool(AttributeData attr, string name, bool defaultValue)
   {
      for (var i = 0; i < attr.NamedArguments.Length; i++)
      {
         if (string.Equals(attr.NamedArguments[i].Key, name, StringComparison.Ordinal)
            && attr.NamedArguments[i].Value.Value is bool b)
         {
            return b;
         }
      }

      return defaultValue;
   }

   private static int GetNamedInt(AttributeData attr, string name, int defaultValue)
   {
      for (var i = 0; i < attr.NamedArguments.Length; i++)
      {
         if (string.Equals(attr.NamedArguments[i].Key, name, StringComparison.Ordinal)
            && attr.NamedArguments[i].Value.Value is int v)
         {
            return v;
         }
      }

      return defaultValue;
   }

   private static byte GetNamedByte(AttributeData attr, string name, byte defaultValue)
   {
      for (var i = 0; i < attr.NamedArguments.Length; i++)
      {
         if (string.Equals(attr.NamedArguments[i].Key, name, StringComparison.Ordinal)
            && attr.NamedArguments[i].Value.Value is byte v)
         {
            return v;
         }
      }

      return defaultValue;
   }
}
