using Microsoft.CodeAnalysis;

namespace Beskar.Validation.Generator;

public sealed partial class ValidationGenerator
{
   private const string DiagnosticCategory = "Beskar.Validation";

   internal const string DiagnosticIdMustBePartial = "BV0001";
   internal const string DiagnosticIdUnsupportedTypeKind = "BV0002";
   internal const string DiagnosticIdInapplicableRule = "BV0003";
   internal const string DiagnosticIdInvalidRuleConfig = "BV0004";
   internal const string DiagnosticIdTargetPropertyNotFound = "BV0005";
   internal const string DiagnosticIdInvalidConditionMember = "BV0006";
   internal const string DiagnosticIdInvalidCustomRuleMethod = "BV0007";
   internal const string DiagnosticIdInvalidParsableType = "BV0008";
   internal const string DiagnosticIdInvalidRegexPattern = "BV0009";
   internal const string DiagnosticIdUniqueKeyPropertyNotFound = "BV0010";
   internal const string DiagnosticIdInvalidBoundLiteral = "BV0011";
   internal const string DiagnosticIdNestedNotValidatable = "BV0012";
   internal const string DiagnosticIdInaccessibleOrErrorType = "BV0013";
   internal const string DiagnosticIdInvalidCrossFieldGroup = "BV0014";

   private static readonly DiagnosticDescriptor MustBePartialRule = new(
      id: DiagnosticIdMustBePartial,
      title: "Validated type must be partial",
      messageFormat: "Type '{0}' (and any enclosing types) must be declared partial to use [Validate]",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor UnsupportedTypeKindRule = new(
      id: DiagnosticIdUnsupportedTypeKind,
      title: "Unsupported type for [Validate]",
      messageFormat: "Type '{0}' cannot use [Validate] because it is static, ref struct, or not a class/struct/record",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InapplicableRule = new(
      id: DiagnosticIdInapplicableRule,
      title: "Validation rule is not applicable to member type",
      messageFormat: "Validation attribute '[{0}]' cannot be applied to member '{1}' of type '{2}'",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidRuleConfigRule = new(
      id: DiagnosticIdInvalidRuleConfig,
      title: "Invalid validation rule configuration",
      messageFormat: "Validation rule '[{0}]' on '{1}' has an invalid configuration: {2}",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor TargetPropertyNotFoundRule = new(
      id: DiagnosticIdTargetPropertyNotFound,
      title: "Cross-field target member not found or incompatible",
      messageFormat: "Cross-field rule '[{0}]' on '{1}' references '{2}', which was not found or is not compatible on '{3}'",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidConditionMemberRule = new(
      id: DiagnosticIdInvalidConditionMember,
      title: "Invalid When/Unless condition member",
      messageFormat: "Condition member '{0}' referenced by '{1}' on '{2}' must be an accessible bool property, bool field, or parameterless bool method",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidCustomRuleMethodRule = new(
      id: DiagnosticIdInvalidCustomRuleMethod,
      title: "Invalid [CustomRule] method signature",
      messageFormat: "Custom rule method '{0}' on '{1}' was not found or has an unsupported signature (expected void M(ref ValidationContext), bool M(), or bool M(TValue))",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidParsableTypeRule = new(
      id: DiagnosticIdInvalidParsableType,
      title: "Invalid [Parsable] target type",
      messageFormat: "Type '{0}' in [Parsable] on '{1}' must be a closed accessible type implementing ISpanParsable<T>",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidRegexPatternRule = new(
      id: DiagnosticIdInvalidRegexPattern,
      title: "Invalid [Pattern] regular expression",
      messageFormat: "Regular expression on '{0}' is invalid: {1}",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor UniqueKeyPropertyNotFoundRule = new(
      id: DiagnosticIdUniqueKeyPropertyNotFound,
      title: "[UniqueItems] KeyProperty not found",
      messageFormat: "KeyProperty '{0}' specified in [UniqueItems] on '{1}' was not found on element type '{2}'",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidBoundLiteralRule = new(
      id: DiagnosticIdInvalidBoundLiteral,
      title: "Invalid numeric or temporal bound literal",
      messageFormat: "Bound literal '{0}' in '[{1}]' on '{2}' could not be parsed as '{3}' using invariant culture",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor NestedNotValidatableRule = new(
      id: DiagnosticIdNestedNotValidatable,
      title: "Nested type is not validatable",
      messageFormat: "Member '{0}' is marked with [{1}], but type '{2}' does not have [Validate] or implement IBeskarValidatable",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Warning,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InaccessibleOrErrorTypeRule = new(
      id: DiagnosticIdInaccessibleOrErrorType,
      title: "Type or enclosing container is inaccessible or unresolved",
      messageFormat: "Cannot generate validator for '{0}' because its declaration or an enclosing type is unresolved or inaccessible",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   private static readonly DiagnosticDescriptor InvalidCrossFieldGroupRule = new(
      id: DiagnosticIdInvalidCrossFieldGroup,
      title: "Invalid cross-field group attribute",
      messageFormat: "Cross-field attribute '[{0}]' on '{1}' requires at least 2 valid properties on the declaring type ({2})",
      category: DiagnosticCategory,
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

   internal static readonly Dictionary<string, DiagnosticDescriptor> DiagnosticDescriptors = new(StringComparer.Ordinal)
   {
      [DiagnosticIdMustBePartial] = MustBePartialRule,
      [DiagnosticIdUnsupportedTypeKind] = UnsupportedTypeKindRule,
      [DiagnosticIdInapplicableRule] = InapplicableRule,
      [DiagnosticIdInvalidRuleConfig] = InvalidRuleConfigRule,
      [DiagnosticIdTargetPropertyNotFound] = TargetPropertyNotFoundRule,
      [DiagnosticIdInvalidConditionMember] = InvalidConditionMemberRule,
      [DiagnosticIdInvalidCustomRuleMethod] = InvalidCustomRuleMethodRule,
      [DiagnosticIdInvalidParsableType] = InvalidParsableTypeRule,
      [DiagnosticIdInvalidRegexPattern] = InvalidRegexPatternRule,
      [DiagnosticIdUniqueKeyPropertyNotFound] = UniqueKeyPropertyNotFoundRule,
      [DiagnosticIdInvalidBoundLiteral] = InvalidBoundLiteralRule,
      [DiagnosticIdNestedNotValidatable] = NestedNotValidatableRule,
      [DiagnosticIdInaccessibleOrErrorType] = InaccessibleOrErrorTypeRule,
      [DiagnosticIdInvalidCrossFieldGroup] = InvalidCrossFieldGroupRule
   };
}
