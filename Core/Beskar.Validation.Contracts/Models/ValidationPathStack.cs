using System.Runtime.CompilerServices;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Inline fixed-capacity segment buffer enabling zero-allocation path traversal up to 16 nesting levels.
/// </summary>
[InlineArray(Capacity)]
public struct ValidationPathStack
{
   /// <summary>Number of inline segments stored directly on the stack.</summary>
   public const int Capacity = 16;

   private ValidationPathSegment _element0;
}
