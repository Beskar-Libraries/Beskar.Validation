using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Shared.Domain;

[FastEnum]
public enum ListingStatus
{
   Unknown = 0,
   Draft = 1,
   Published = 2,
   Archived = 3
}
