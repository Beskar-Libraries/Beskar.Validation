using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Permitted URI shapes for URL validation.
/// </summary>
[FastEnum]
public enum UriConstraintKind : byte
{
   /// <summary>Requires an absolute <c>http</c> or <c>https</c> URI.</summary>
   HttpOrHttps = 0,

   /// <summary>Requires an absolute <c>https</c> URI.</summary>
   HttpsOnly = 1,

   /// <summary>Requires any well-formed absolute URI.</summary>
   Absolute = 2,

   /// <summary>Requires a relative URI without a scheme.</summary>
   Relative = 3,

   /// <summary>Allows either an absolute or relative well-formed URI.</summary>
   RelativeOrAbsolute = 4
}
