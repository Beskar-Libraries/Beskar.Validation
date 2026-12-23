namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a well-formed BCP-47 language tag (for example, <c>"en"</c>, <c>"en-US"</c>, <c>"zh-Hans-CN"</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class Bcp47LanguageAttribute : ValidationRuleAttribute;
