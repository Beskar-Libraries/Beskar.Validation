using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is a valid IPv4 or IPv6 address using zero-allocation span parsing with optional network range defenses.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class IpAddressAttribute(IpAddressFamily family = IpAddressFamily.Any) : ValidationRuleAttribute
{
   /// <summary>Permitted address family.</summary>
   public IpAddressFamily Family { get; } = family;

   /// <summary>When <see langword="true"/>, rejects loopback addresses (<c>127.0.0.0/8</c>, <c>::1</c>, and IPv4-mapped loopback).</summary>
   public bool DisallowLoopback { get; init; }

   /// <summary>When <see langword="true"/>, rejects private, link-local, and unique-local ranges.</summary>
   public bool DisallowPrivate { get; init; }

   /// <summary>When <see langword="true"/>, rejects multicast addresses.</summary>
   public bool DisallowMulticast { get; init; }
}
