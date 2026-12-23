using System.Net;
using System.Net.Sockets;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Helpers;

/// <summary>
/// Zero-allocation, ReDoS-proof network format validators with SSRF and private-range defenses.
/// </summary>
public static class ValidationNetworkHelpers
{
   /// <summary>Validates an email address in linear time without regular expressions.</summary>
   public static bool IsValidEmail(ReadOnlySpan<char> value, bool requireTopLevelDomain)
   {
      if (value.Length < 3 || value.Length > 254)
      {
         return false;
      }

      var atIndex = value.IndexOf('@');

      if (atIndex <= 0 || atIndex > 64 || atIndex == value.Length - 1)
      {
         return false;
      }

      if (value[(atIndex + 1)..].IndexOf('@') >= 0)
      {
         return false;
      }

      var local = value[..atIndex];
      var domain = value[(atIndex + 1)..];

      if (local[0] == '.' || local[^1] == '.')
      {
         return false;
      }

      var prevDot = false;

      for (var i = 0; i < local.Length; i++)
      {
         var c = local[i];

         if (c == '.')
         {
            if (prevDot)
            {
               return false;
            }

            prevDot = true;
            continue;
         }

         prevDot = false;

         if (!IsEmailLocalChar(c))
         {
            return false;
         }
      }

      return IsValidHostname(domain, requireTopLevelDomain);
   }

   /// <summary>Validates an RFC 1035 / RFC 1123 DNS hostname.</summary>
   public static bool IsValidHostname(ReadOnlySpan<char> value, bool requireDot)
   {
      if (value.Length == 0 || value.Length > 253)
      {
         return false;
      }

      if (value[0] == '.' || value[^1] == '.')
      {
         return false;
      }

      var labelLength = 0;
      var dotCount = 0;
      var lastLabelAllDigits = true;

      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (c == '.')
         {
            if (labelLength == 0 || value[i - 1] == '-')
            {
               return false;
            }

            labelLength = 0;
            dotCount++;
            lastLabelAllDigits = true;
            continue;
         }

         if (labelLength == 0 && c == '-')
         {
            return false;
         }

         if (!char.IsAsciiLetterOrDigit(c) && c != '-')
         {
            return false;
         }

         if (!char.IsAsciiDigit(c))
         {
            lastLabelAllDigits = false;
         }

         labelLength++;

         if (labelLength > 63)
         {
            return false;
         }
      }

      if (labelLength == 0 || value[^1] == '-')
      {
         return false;
      }

      if (requireDot && (dotCount == 0 || labelLength < 2 || lastLabelAllDigits))
      {
         return false;
      }

      return true;
   }

   /// <summary>Validates a URI against scheme, structure, and optional SSRF constraints.</summary>
   public static bool IsValidUrl(
      string value,
      UriConstraintKind kind,
      bool disallowLocalhost,
      bool disallowPrivateIp,
      bool disallowUserInfo)
   {
      if (string.IsNullOrEmpty(value))
      {
         return false;
      }

      var span = value.AsSpan();

      for (var i = 0; i < span.Length; i++)
      {
         if (char.IsControl(span[i]) || char.IsWhiteSpace(span[i]) || span[i] == '\\')
         {
            return false;
         }
      }

      if (span.StartsWith("//".AsSpan()))
      {
         return false;
      }

      var uriKind = kind switch
      {
         UriConstraintKind.Relative => UriKind.Relative,
         UriConstraintKind.RelativeOrAbsolute => UriKind.RelativeOrAbsolute,
         _ => UriKind.Absolute
      };

      if (!Uri.TryCreate(value, uriKind, out var uri))
      {
         return false;
      }

      if (kind == UriConstraintKind.Relative)
      {
         return !uri.IsAbsoluteUri;
      }

      if (kind == UriConstraintKind.RelativeOrAbsolute && !uri.IsAbsoluteUri)
      {
         return true;
      }

      if (!uri.IsAbsoluteUri)
      {
         return false;
      }

      if (kind == UriConstraintKind.HttpOrHttps
         && !uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
         && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
      {
         return false;
      }

      if (kind == UriConstraintKind.HttpsOnly
         && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
      {
         return false;
      }

      if (disallowUserInfo && (!string.IsNullOrEmpty(uri.UserInfo) || AuthorityContainsAtSign(span)))
      {
         return false;
      }

      var host = uri.IdnHost;

      if (string.IsNullOrEmpty(host))
      {
         return false;
      }

      var hostSpan = host.AsSpan();

      if (hostSpan.Length >= 2 && hostSpan[0] == '[' && hostSpan[^1] == ']')
      {
         hostSpan = hostSpan[1..^1];
      }

      if (hostSpan.IndexOf('%') >= 0)
      {
         return false;
      }

      hostSpan = hostSpan.TrimEnd('.');

      if (hostSpan.IsEmpty)
      {
         return false;
      }

      if (disallowLocalhost && IsLocalhostName(hostSpan))
      {
         return false;
      }

      if ((disallowLocalhost || disallowPrivateIp) && IPAddress.TryParse(hostSpan, out var ip))
      {
         if (disallowLocalhost && IsLoopbackOrEmbeddedLoopback(ip))
         {
            return false;
         }

         if (disallowPrivateIp && (IsPrivateOrReserved(ip) || IsMulticast(ip)))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Validates an IPv4 or IPv6 address literal with family and range checks.</summary>
   public static bool IsValidIpAddress(
      ReadOnlySpan<char> value,
      IpAddressFamily family,
      bool disallowLoopback,
      bool disallowPrivate,
      bool disallowMulticast)
   {
      if (value.Length == 0 || value.IndexOfAny('%', '[', ']') >= 0)
      {
         return false;
      }

      for (var i = 0; i < value.Length; i++)
      {
         if (char.IsWhiteSpace(value[i]) || char.IsControl(value[i]))
         {
            return false;
         }
      }

      if (!IPAddress.TryParse(value, out var ip))
      {
         return false;
      }

      if (ip.AddressFamily == AddressFamily.InterNetwork && !IsStrictDottedQuadIPv4(value))
      {
         return false;
      }

      if (ip.AddressFamily == AddressFamily.InterNetworkV6 && value.IndexOf(':') < 0)
      {
         return false;
      }

      if (family == IpAddressFamily.IPv4 && ip.AddressFamily != AddressFamily.InterNetwork)
      {
         return false;
      }

      if (family == IpAddressFamily.IPv6 && ip.AddressFamily != AddressFamily.InterNetworkV6)
      {
         return false;
      }

      if (disallowLoopback && IsLoopbackOrEmbeddedLoopback(ip))
      {
         return false;
      }

      if (disallowPrivate && IsPrivateOrReserved(ip))
      {
         return false;
      }

      if (disallowMulticast && IsMulticast(ip))
      {
         return false;
      }

      return true;
   }

   /// <summary>Validates E.164 or formatted international phone numbers in linear time.</summary>
   public static bool IsValidPhoneNumber(ReadOnlySpan<char> value, bool requireE164)
   {
      if (value.Length == 0)
      {
         return false;
      }

      if (requireE164)
      {
         if (value.Length < 8 || value.Length > 16 || value[0] != '+' || value[1] < '1' || value[1] > '9')
         {
            return false;
         }

         for (var i = 2; i < value.Length; i++)
         {
            if (!char.IsAsciiDigit(value[i]))
            {
               return false;
            }
         }

         return true;
      }

      if (value.Length > 32)
      {
         return false;
      }

      if (value[0] is not ('+' or '(') && !char.IsAsciiDigit(value[0]))
      {
         return false;
      }

      if (value[^1] != ')' && !char.IsAsciiDigit(value[^1]))
      {
         return false;
      }

      var hasPlus = value[0] == '+';
      var digits = 0;
      var inParens = false;
      var digitsInCurrentParens = 0;
      var prevSeparator = false;

      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (char.IsAsciiDigit(c))
         {
            if (digits == 0 && hasPlus && c == '0')
            {
               return false;
            }

            digits++;
            prevSeparator = false;

            if (inParens)
            {
               digitsInCurrentParens++;
            }
         }
         else if (c == '+')
         {
            if (i != 0)
            {
               return false;
            }

            prevSeparator = false;
         }
         else if (c == '(')
         {
            if (inParens)
            {
               return false;
            }

            inParens = true;
            digitsInCurrentParens = 0;
            prevSeparator = false;
         }
         else if (c == ')')
         {
            if (!inParens || digitsInCurrentParens == 0)
            {
               return false;
            }

            inParens = false;
            prevSeparator = false;
         }
         else if (c is ' ' or '-' or '.')
         {
            if (prevSeparator || (i == 1 && hasPlus))
            {
               return false;
            }

            prevSeparator = true;
         }
         else
         {
            return false;
         }
      }

      return !inParens && !prevSeparator && digits is >= 7 and <= 15;
   }

   private static bool AuthorityContainsAtSign(ReadOnlySpan<char> value)
   {
      var schemeSep = value.IndexOf("://".AsSpan());

      if (schemeSep < 0)
      {
         return false;
      }

      var rest = value[(schemeSep + 3)..];
      var end = rest.IndexOfAny('/', '?', '#');
      var authority = end < 0 ? rest : rest[..end];
      return authority.IndexOf('@') >= 0;
   }

   private static bool IsStrictDottedQuadIPv4(ReadOnlySpan<char> value)
   {
      if (value.Length is < 7 or > 15)
      {
         return false;
      }

      var octets = 0;
      var octetLen = 0;
      var octetVal = 0;

      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (c == '.')
         {
            if (octetLen == 0 || octets >= 3)
            {
               return false;
            }

            octets++;
            octetLen = 0;
            octetVal = 0;
            continue;
         }

         if (!char.IsAsciiDigit(c))
         {
            return false;
         }

         if (octetLen == 1 && octetVal == 0)
         {
            return false;
         }

         octetVal = (octetVal * 10) + (c - '0');
         octetLen++;

         if (octetLen > 3 || octetVal > 255)
         {
            return false;
         }
      }

      return octets == 3 && octetLen > 0;
   }

   private static bool IsEmailLocalChar(char c)
      => char.IsAsciiLetterOrDigit(c)
         || c is '!' or '#' or '$' or '%' or '&' or '\'' or '*' or '+' or '-' or '/' or '=' or '?' or '^' or '_' or '`' or '{' or '|' or '}' or '~';

   private static bool IsLocalhostName(ReadOnlySpan<char> host)
      => host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
         || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
         || host.Equals("localhost.localdomain", StringComparison.OrdinalIgnoreCase)
         || host.EndsWith(".localhost.localdomain", StringComparison.OrdinalIgnoreCase)
         || host.Equals("ip6-localhost", StringComparison.OrdinalIgnoreCase)
         || host.Equals("ip6-loopback", StringComparison.OrdinalIgnoreCase);

   private static bool IsLoopbackOrEmbeddedLoopback(IPAddress address)
   {
      if (address.IsIPv4MappedToIPv6)
      {
         var mapped = address.MapToIPv4();
         return IPAddress.IsLoopback(mapped) || mapped.Equals(IPAddress.Any);
      }

      if (IPAddress.IsLoopback(address)
         || address.Equals(IPAddress.Any)
         || address.Equals(IPAddress.IPv6Any))
      {
         return true;
      }

      if (address.AddressFamily == AddressFamily.InterNetworkV6)
      {
         Span<byte> b = stackalloc byte[16];
         address.TryWriteBytes(b, out _);

         if (IsAllZero(b[..12]) && IsEmbeddedLoopbackOrUnspecifiedIPv4(b[12..]))
         {
            return true;
         }

         if (IsAllZero(b[..8]) && b[8] == 0xFF && b[9] == 0xFF && b[10] == 0 && b[11] == 0
            && IsEmbeddedLoopbackOrUnspecifiedIPv4(b[12..]))
         {
            return true;
         }

         if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B
            && (IsAllZero(b.Slice(4, 8)) || (b[4] == 0x00 && b[5] == 0x01))
            && IsEmbeddedLoopbackOrUnspecifiedIPv4(b[12..]))
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x02 && IsEmbeddedLoopbackOrUnspecifiedIPv4(b.Slice(2, 4)))
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x00)
         {
            var c0 = (byte)~b[12];
            var c1 = (byte)~b[13];
            var c2 = (byte)~b[14];
            var c3 = (byte)~b[15];

            if (c0 == 127 || (c0 == 0 && c1 == 0 && c2 == 0 && c3 == 0))
            {
               return true;
            }
         }
      }

      return false;
   }

   private static bool IsEmbeddedLoopbackOrUnspecifiedIPv4(ReadOnlySpan<byte> ipv4)
      => ipv4[0] == 127 || (ipv4[0] == 0 && ipv4[1] == 0 && ipv4[2] == 0 && ipv4[3] == 0);

   private static bool IsPrivateOrReserved(IPAddress address)
   {
      var effective = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

      if (IsLoopbackOrEmbeddedLoopback(effective))
      {
         return true;
      }

      if (effective.AddressFamily == AddressFamily.InterNetwork)
      {
         Span<byte> b = stackalloc byte[4];
         effective.TryWriteBytes(b, out _);
         return IsPrivateOrReservedIPv4(b[0], b[1], b[2], b[3]);
      }

      if (effective.AddressFamily == AddressFamily.InterNetworkV6)
      {
         Span<byte> b = stackalloc byte[16];
         effective.TryWriteBytes(b, out _);

         if (effective.Equals(IPAddress.IPv6Any)
            || effective.Equals(IPAddress.IPv6None)
            || effective.IsIPv6LinkLocal
            || effective.IsIPv6SiteLocal)
         {
            return true;
         }

         if ((b[0] & 0xFE) == 0xFC)
         {
            return true;
         }

         if (IsAllZero(b[..12]))
         {
            return true;
         }

         if (IsAllZero(b[..8]) && b[8] == 0xFF && b[9] == 0xFF && b[10] == 0 && b[11] == 0)
         {
            return true;
         }

         if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B)
         {
            return true;
         }

         if (b[0] == 0x01 && b[1] == 0x00 && IsAllZero(b.Slice(2, 6)))
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x00)
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x02 && b[4] == 0x00 && b[5] == 0x00)
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8)
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && ((b[3] & 0xF0) == 0x10 || (b[3] & 0xF0) == 0x20))
         {
            return true;
         }

         if (b[0] == 0x3F && b[1] == 0xFF && (b[2] & 0xF0) == 0x00)
         {
            return true;
         }

         if (b[0] == 0x5F && b[1] == 0x00)
         {
            return true;
         }

         if (b[0] == 0x20 && b[1] == 0x02)
         {
            return true;
         }
      }

      return false;
   }

   private static bool IsPrivateOrReservedIPv4(byte b0, byte b1, byte b2, byte b3)
      => b0 == 0
         || b0 == 10
         || b0 == 127
         || (b0 == 100 && b1 is >= 64 and <= 127)
         || (b0 == 169 && b1 == 254)
         || (b0 == 172 && b1 is >= 16 and <= 31)
         || (b0 == 192 && b1 == 0 && b2 is 0 or 2)
         || (b0 == 192 && b1 == 168)
         || (b0 == 198 && b1 is 18 or 19)
         || (b0 == 198 && b1 == 51 && b2 == 100)
         || (b0 == 203 && b1 == 0 && b2 == 113)
         || b0 >= 240
         || (b0 == 255 && b1 == 255 && b2 == 255 && b3 == 255);

   private static bool IsAllZero(ReadOnlySpan<byte> bytes)
   {
      for (var i = 0; i < bytes.Length; i++)
      {
         if (bytes[i] != 0)
         {
            return false;
         }
      }

      return true;
   }

   private static bool IsMulticast(IPAddress address)
   {
      var effective = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

      if (effective.AddressFamily == AddressFamily.InterNetwork)
      {
         Span<byte> b = stackalloc byte[4];
         effective.TryWriteBytes(b, out _);
         return b[0] is >= 224 and <= 239;
      }

      return effective.IsIPv6Multicast;
   }
}
