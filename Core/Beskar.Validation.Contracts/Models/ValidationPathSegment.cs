using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Stack-allocated path segment stored inside <see cref="ValidationPathStack"/> to avoid string allocations on valid paths.
/// </summary>
public readonly struct ValidationPathSegment
{
   private ValidationPathSegment(ValidationPathSegmentKind kind, string? text, int index)
   {
      Kind = kind;
      Text = text;
      Index = index;
   }

   /// <summary>Segment discriminator.</summary>
   public ValidationPathSegmentKind Kind { get; }

   /// <summary>Property name or dictionary key text.</summary>
   public string? Text { get; }

   /// <summary>Collection index when <see cref="Kind"/> is <see cref="ValidationPathSegmentKind.Index"/>.</summary>
   public int Index { get; }

   /// <summary>Creates a property name segment.</summary>
   public static ValidationPathSegment ForProperty(string name)
      => new(ValidationPathSegmentKind.Property, name, 0);

   /// <summary>Creates a collection index segment.</summary>
   public static ValidationPathSegment ForIndex(int index)
      => new(ValidationPathSegmentKind.Index, null, index);

   /// <summary>Creates a dictionary key segment.</summary>
   public static ValidationPathSegment ForDictionaryKey(string key)
      => new(ValidationPathSegmentKind.DictionaryKey, key, 0);
}
