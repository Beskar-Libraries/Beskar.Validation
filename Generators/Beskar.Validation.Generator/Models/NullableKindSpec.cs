namespace Beskar.Validation.Generator.Models;

internal enum NullableKindSpec : byte
{
   NonNullableValue = 0,
   NullableValue = 1,
   NonNullableRef = 2,
   NullableRef = 3,
   ObliviousRef = 4
}
