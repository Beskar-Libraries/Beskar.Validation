using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Permitted IP address families for IP validation.
/// </summary>
[FastEnum]
public enum IpAddressFamily : byte
{
   /// <summary>Accepts both IPv4 and IPv6 addresses.</summary>
   Any = 0,

   /// <summary>Accepts only IPv4 addresses.</summary>
   IPv4 = 1,

   /// <summary>Accepts only IPv6 addresses.</summary>
   IPv6 = 2
}
