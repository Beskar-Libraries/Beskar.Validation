namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates an ISO 13616 International Bank Account Number (IBAN) using country length tables and mod-97 checksum verification.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class IbanAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/> (default), ignores spaces while validating.</summary>
   public bool AllowSpaces { get; init; } = true;
}
