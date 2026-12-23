using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Example.Core;

[FastEnum]
public enum AccountTier
{
   Unknown = 0,
   Starter = 1,
   Pro = 2,
   Enterprise = 3
}
