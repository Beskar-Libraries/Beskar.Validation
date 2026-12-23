namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a valid E.164 (<c>+15551234567</c>) or formatted international phone number.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class PhoneNumberAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, enforces strict E.164 format (<c>+</c> followed by 7 to 15 digits with non-zero leading country digit).</summary>
   public bool RequireE164 { get; init; } = true;
}
