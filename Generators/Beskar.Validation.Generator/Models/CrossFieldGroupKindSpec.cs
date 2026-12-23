namespace Beskar.Validation.Generator.Models;

internal enum CrossFieldGroupKindSpec : byte
{
   MutuallyExclusive = 0,
   AtLeastOneRequired = 1,
   AllOrNone = 2
}
