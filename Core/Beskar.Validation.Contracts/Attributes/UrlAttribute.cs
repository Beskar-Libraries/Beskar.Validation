using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a well-formed URI with optional HTTPS-only and SSRF defenses.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class UrlAttribute(UriConstraintKind kind = UriConstraintKind.HttpOrHttps) : ValidationRuleAttribute
{
   /// <summary>Permitted URI kind (defaults to <see cref="UriConstraintKind.HttpOrHttps"/>).</summary>
   public UriConstraintKind Kind { get; } = kind;

   /// <summary>When <see langword="true"/>, rejects <c>localhost</c> and loopback hostnames or IP addresses (SSRF defense).</summary>
   public bool DisallowLocalhost { get; init; }

   /// <summary>When <see langword="true"/>, rejects RFC 1918 / RFC 4193 private and link-local IP literals (SSRF defense).</summary>
   public bool DisallowPrivateIp { get; init; }

   /// <summary>When <see langword="true"/> (default), rejects embedded <c>user:pass@</c> credentials in URIs.</summary>
   public bool DisallowUserInfo { get; init; } = true;
}
