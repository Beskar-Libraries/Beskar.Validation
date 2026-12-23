using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Discriminator for a stack-allocated validation path segment.
/// </summary>
[FastEnum]
public enum ValidationPathSegmentKind : byte
{
   /// <summary>A named object property segment.</summary>
   Property = 0,

   /// <summary>A zero-based numeric collection index segment.</summary>
   Index = 1,

   /// <summary>A stringified dictionary key segment.</summary>
   DictionaryKey = 2
}
