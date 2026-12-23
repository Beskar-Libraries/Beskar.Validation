using System.Runtime.CompilerServices;
using Beskar.Localization.Contracts.Models;

namespace Beskar.Validation.Localization.Internal;

/// <summary>
/// Stack-allocated fixed-capacity buffer holding up to 6 <see cref="LocalizationArgument"/> values without heap allocation.
/// </summary>
[InlineArray(Capacity)]
internal struct LocalizationArgumentBuffer
{
   public const int Capacity = 6;

   private LocalizationArgument _element0;
}
