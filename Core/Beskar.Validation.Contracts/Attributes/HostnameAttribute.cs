namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is an RFC 1035 / RFC 1123 DNS hostname.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class HostnameAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, requires at least one dot (multi-label domain).</summary>
   public bool RequireDot { get; init; }
}
