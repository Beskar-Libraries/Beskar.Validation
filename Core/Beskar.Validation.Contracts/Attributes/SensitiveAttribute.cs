namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Marks a member as containing sensitive data (passwords, tokens, payment numbers) so its value is always redacted in validation diagnostics.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class SensitiveAttribute : Attribute;
