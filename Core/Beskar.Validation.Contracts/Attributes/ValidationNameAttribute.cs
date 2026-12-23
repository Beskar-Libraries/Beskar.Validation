namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Overrides the property name emitted in validation error paths and RFC 7807 payloads.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ValidationNameAttribute(string name) : Attribute
{
   /// <summary>Custom property path segment name.</summary>
   public string Name { get; } = name;
}
