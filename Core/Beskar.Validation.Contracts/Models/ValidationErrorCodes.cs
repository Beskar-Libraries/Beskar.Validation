namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Canonical machine-readable dotted validation error codes emitted by built-in rules.
/// </summary>
public static class ValidationErrorCodes
{
   /// <summary>The validated root model reference was null.</summary>
   public const string NullInstance = "validation.null_instance";

   /// <summary>A required field was null, empty, whitespace, default, or omitted.</summary>
   public const string Required = "validation.required";

   /// <summary>A field that disallows null was null.</summary>
   public const string NotNull = "validation.not_null";

   /// <summary>A string, collection, GUID, identifier, or temporal value was empty.</summary>
   public const string NotEmpty = "validation.not_empty";

   /// <summary>A value-type field held its uninitialized default value.</summary>
   public const string NotDefault = "validation.not_default";

   /// <summary>A PATCH or optional field was omitted when explicit specification is required.</summary>
   public const string PatchOmitted = "validation.patch.omitted";

   /// <summary>A PATCH or optional field was explicitly set to null when null is forbidden.</summary>
   public const string PatchNullNotAllowed = "validation.patch.null_not_allowed";

   /// <summary>A string or collection length fell outside the permitted bounds.</summary>
   public const string Length = "validation.length";

   /// <summary>A string or collection was shorter than the minimum length.</summary>
   public const string MinLength = "validation.min_length";

   /// <summary>A string or collection exceeded the maximum length.</summary>
   public const string MaxLength = "validation.max_length";

   /// <summary>A string or collection did not match the exact required length.</summary>
   public const string ExactLength = "validation.exact_length";

   /// <summary>A numeric or comparable value fell outside the permitted range.</summary>
   public const string Range = "validation.range";

   /// <summary>A numeric or comparable value was below the permitted minimum.</summary>
   public const string Min = "validation.min";

   /// <summary>A numeric or comparable value exceeded the permitted maximum.</summary>
   public const string Max = "validation.max";

   /// <summary>A value was not strictly greater than the threshold.</summary>
   public const string GreaterThan = "validation.greater_than";

   /// <summary>A value was not strictly less than the threshold.</summary>
   public const string LessThan = "validation.less_than";

   /// <summary>A numeric value was not strictly positive (&gt; 0).</summary>
   public const string Positive = "validation.positive";

   /// <summary>A numeric value was negative (&lt; 0).</summary>
   public const string NonNegative = "validation.non_negative";

   /// <summary>A numeric value was not strictly negative (&lt; 0).</summary>
   public const string Negative = "validation.negative";

   /// <summary>A numeric value was strictly positive (&gt; 0) when non-positive was required.</summary>
   public const string NonPositive = "validation.non_positive";

   /// <summary>A floating-point value was NaN or infinite.</summary>
   public const string Finite = "validation.finite";

   /// <summary>A decimal value exceeded allowed total precision or fractional scale.</summary>
   public const string PrecisionScale = "validation.precision_scale";

   /// <summary>A numeric value was not an exact multiple of the configured step.</summary>
   public const string MultipleOf = "validation.multiple_of";

   /// <summary>A string was not a valid email address.</summary>
   public const string Email = "validation.email";

   /// <summary>A string did not satisfy the configured URI constraints.</summary>
   public const string Url = "validation.url";

   /// <summary>A string was not a valid IP address matching the configured constraints.</summary>
   public const string IpAddress = "validation.ip_address";

   /// <summary>A string was not a valid DNS hostname.</summary>
   public const string Hostname = "validation.hostname";

   /// <summary>A string was not a valid E.164 or international phone number.</summary>
   public const string PhoneNumber = "validation.phone_number";

   /// <summary>A string failed payment card Luhn or network prefix validation.</summary>
   public const string CreditCard = "validation.credit_card";

   /// <summary>A string failed ISO 13616 IBAN format or mod-97 checksum validation.</summary>
   public const string Iban = "validation.iban";

   /// <summary>A string was not a valid ISO 3166-1 alpha-2 country code.</summary>
   public const string IsoCountryCode = "validation.iso_country_code";

   /// <summary>A string was not a valid ISO 4217 3-letter currency code.</summary>
   public const string IsoCurrencyCode = "validation.iso_currency_code";

   /// <summary>A string was not a valid BCP-47 language tag.</summary>
   public const string Bcp47Language = "validation.bcp47_language";

   /// <summary>A string was not a valid GUID or did not match the required UUID version.</summary>
   public const string GuidFormat = "validation.guid";

   /// <summary>A string was not valid standard Base64.</summary>
   public const string Base64 = "validation.base64";

   /// <summary>A string was not valid URL-safe Base64.</summary>
   public const string Base64Url = "validation.base64_url";

   /// <summary>A string contained non-hexadecimal characters or invalid hex length.</summary>
   public const string Hex = "validation.hex";

   /// <summary>A string was not valid JSON.</summary>
   public const string JsonString = "validation.json";

   /// <summary>A string was not a valid URL-safe lowercase slug.</summary>
   public const string Slug = "validation.slug";

   /// <summary>A string was not a valid Semantic Versioning 2.0.0 version string.</summary>
   public const string SemVer = "validation.semver";

   /// <summary>A string contained non-ASCII characters.</summary>
   public const string Ascii = "validation.ascii";

   /// <summary>A string contained non-alphabetic characters.</summary>
   public const string Alpha = "validation.alpha";

   /// <summary>A string contained non-alphanumeric characters.</summary>
   public const string AlphaNumeric = "validation.alphanumeric";

   /// <summary>A string contained non-digit characters.</summary>
   public const string DigitsOnly = "validation.digits_only";

   /// <summary>A string contained whitespace characters.</summary>
   public const string NoWhitespace = "validation.no_whitespace";

   /// <summary>A string contained forbidden control, CR, LF, or null characters.</summary>
   public const string NoControlChars = "validation.no_control_chars";

   /// <summary>A string contained leading or trailing whitespace.</summary>
   public const string Trimmed = "validation.trimmed";

   /// <summary>A string did not start with the required prefix.</summary>
   public const string StartsWith = "validation.starts_with";

   /// <summary>A string did not end with the required suffix.</summary>
   public const string EndsWith = "validation.ends_with";

   /// <summary>A string did not contain the required substring.</summary>
   public const string Contains = "validation.contains";

   /// <summary>A string contained a forbidden substring.</summary>
   public const string DoesNotContain = "validation.does_not_contain";

   /// <summary>A string did not match the configured regular expression pattern.</summary>
   public const string Pattern = "validation.pattern";

   /// <summary>A regular expression evaluation exceeded its safety timeout.</summary>
   public const string PatternTimeout = "validation.pattern.timeout";

   /// <summary>A value was not in the permitted set of values.</summary>
   public const string AllowedValues = "validation.allowed_values";

   /// <summary>A value matched a forbidden entry.</summary>
   public const string DisallowedValues = "validation.disallowed_values";

   /// <summary>A string could not be parsed as the target <c>ISpanParsable&lt;T&gt;</c> type.</summary>
   public const string Parsable = "validation.parsable";

   /// <summary>An enum value was not a defined member or contained undefined flag bits.</summary>
   public const string DefinedEnum = "validation.enum.undefined";

   /// <summary>A <c>[TypeSafeId]</c> identifier was empty or default.</summary>
   public const string TypeSafeIdEmpty = "validation.id.empty";

   /// <summary>A temporal value was not in the past.</summary>
   public const string InPast = "validation.in_past";

   /// <summary>A temporal value was not in the future.</summary>
   public const string InFuture = "validation.in_future";

   /// <summary>A temporal value fell outside the allowed lookback window.</summary>
   public const string WithinPast = "validation.within_past";

   /// <summary>A temporal value fell outside the allowed lookahead window.</summary>
   public const string WithinFuture = "validation.within_future";

   /// <summary>A birth date did not meet the minimum required age.</summary>
   public const string MinAge = "validation.min_age";

   /// <summary>A birth date exceeded the maximum permitted age.</summary>
   public const string MaxAge = "validation.max_age";

   /// <summary>A property did not equal the target comparison property.</summary>
   public const string EqualToProperty = "validation.equal_to";

   /// <summary>A property unexpectedly equaled the target comparison property.</summary>
   public const string NotEqualToProperty = "validation.not_equal_to";

   /// <summary>A property was not strictly greater than the target comparison property.</summary>
   public const string GreaterThanProperty = "validation.greater_than_property";

   /// <summary>A property was not greater than or equal to the target comparison property.</summary>
   public const string GreaterThanOrEqualToProperty = "validation.greater_than_or_equal_property";

   /// <summary>A property was not strictly less than the target comparison property.</summary>
   public const string LessThanProperty = "validation.less_than_property";

   /// <summary>A property was not less than or equal to the target comparison property.</summary>
   public const string LessThanOrEqualToProperty = "validation.less_than_or_equal_property";

   /// <summary>A field was populated when it is prohibited by a cross-field condition.</summary>
   public const string Prohibited = "validation.prohibited";

   /// <summary>More than one mutually exclusive property was supplied.</summary>
   public const string MutuallyExclusive = "validation.mutually_exclusive";

   /// <summary>None of the properties in an at-least-one-required group was supplied.</summary>
   public const string AtLeastOneRequired = "validation.at_least_one_required";

   /// <summary>Only a subset of properties in an all-or-none group was supplied.</summary>
   public const string AllOrNone = "validation.all_or_none";

   /// <summary>A collection contained duplicate elements or duplicate key values.</summary>
   public const string UniqueItems = "validation.unique_items";

   /// <summary>A custom validation predicate returned false.</summary>
   public const string CustomRule = "validation.custom";

   /// <summary>Nested object or collection traversal exceeded the configured maximum depth.</summary>
   public const string MaxDepth = "validation.max_depth";
}
