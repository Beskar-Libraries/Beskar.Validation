using System.Collections;

namespace Beskar.Validation.Helpers;

/// <summary>
/// Allocation-conscious collection count and uniqueness helpers supporting arrays, lists, spans, and arbitrary enumerables.
/// </summary>
public static class ValidationCollectionHelpers
{
   /// <summary>Checks that all items in <paramref name="items"/> are unique, avoiding allocations for small collections (&lt;= 8 elements).</summary>
   public static bool AreItemsUnique<T>(ReadOnlySpan<T> items, IEqualityComparer<T>? comparer = null)
   {
      var count = items.Length;

      if (count <= 1)
      {
         return true;
      }

      var effectiveComparer = comparer ?? EqualityComparer<T>.Default;

      if (count <= 8)
      {
         for (var i = 0; i < count; i++)
         {
            for (var j = i + 1; j < count; j++)
            {
               if (effectiveComparer.Equals(items[i], items[j]))
               {
                  return false;
               }
            }
         }

         return true;
      }

      var seen = new HashSet<T>(count, effectiveComparer);

      for (var i = 0; i < count; i++)
      {
         if (!seen.Add(items[i]))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Checks that all items in <paramref name="items"/> are unique, avoiding allocations for small lists.</summary>
   public static bool AreItemsUnique<T>(IReadOnlyList<T> items, IEqualityComparer<T>? comparer = null)
   {
      var count = items.Count;

      if (count <= 1)
      {
         return true;
      }

      var effectiveComparer = comparer ?? EqualityComparer<T>.Default;

      if (count <= 8)
      {
         for (var i = 0; i < count; i++)
         {
            var left = items[i];

            for (var j = i + 1; j < count; j++)
            {
               if (effectiveComparer.Equals(left, items[j]))
               {
                  return false;
               }
            }
         }

         return true;
      }

      var seen = new HashSet<T>(count, effectiveComparer);

      for (var i = 0; i < count; i++)
      {
         if (!seen.Add(items[i]))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Checks that all items in an arbitrary <see cref="IEnumerable{T}"/> are unique.</summary>
   public static bool AreItemsUnique<T>(IEnumerable<T> items, IEqualityComparer<T>? comparer = null)
   {
      if (items is T[] array)
      {
         return AreItemsUnique((ReadOnlySpan<T>)array, comparer);
      }

      if (items is IReadOnlyList<T> list)
      {
         return AreItemsUnique(list, comparer);
      }

      var seen = new HashSet<T>(comparer ?? EqualityComparer<T>.Default);

      foreach (var item in items)
      {
         if (!seen.Add(item))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Checks that all projected keys in <paramref name="items"/> are unique without allocating on small spans.</summary>
   public static bool AreKeysUnique<TItem, TKey>(
      ReadOnlySpan<TItem> items,
      Func<TItem, TKey> keySelector,
      IEqualityComparer<TKey>? comparer = null)
   {
      var count = items.Length;

      if (count <= 1)
      {
         return true;
      }

      var effectiveComparer = comparer ?? EqualityComparer<TKey>.Default;

      if (count <= 8)
      {
         for (var i = 0; i < count; i++)
         {
            var leftItem = items[i];

            if (leftItem is null)
            {
               continue;
            }

            var leftKey = keySelector(leftItem);

            for (var j = i + 1; j < count; j++)
            {
               var rightItem = items[j];

               if (rightItem is null)
               {
                  continue;
               }

               if (effectiveComparer.Equals(leftKey, keySelector(rightItem)))
               {
                  return false;
               }
            }
         }

         return true;
      }

      var seen = new HashSet<TKey>(count, effectiveComparer);

      for (var i = 0; i < count; i++)
      {
         var item = items[i];

         if (item is null)
         {
            continue;
         }

         if (!seen.Add(keySelector(item)))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Checks that all projected keys in <paramref name="items"/> are unique without allocating on small lists.</summary>
   public static bool AreKeysUnique<TItem, TKey>(
      IReadOnlyList<TItem> items,
      Func<TItem, TKey> keySelector,
      IEqualityComparer<TKey>? comparer = null)
   {
      var count = items.Count;

      if (count <= 1)
      {
         return true;
      }

      var effectiveComparer = comparer ?? EqualityComparer<TKey>.Default;

      if (count <= 8)
      {
         for (var i = 0; i < count; i++)
         {
            var leftItem = items[i];

            if (leftItem is null)
            {
               continue;
            }

            var leftKey = keySelector(leftItem);

            for (var j = i + 1; j < count; j++)
            {
               var rightItem = items[j];

               if (rightItem is null)
               {
                  continue;
               }

               if (effectiveComparer.Equals(leftKey, keySelector(rightItem)))
               {
                  return false;
               }
            }
         }

         return true;
      }

      var seen = new HashSet<TKey>(count, effectiveComparer);

      for (var i = 0; i < count; i++)
      {
         var item = items[i];

         if (item is null)
         {
            continue;
         }

         if (!seen.Add(keySelector(item)))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Checks that all projected keys in an arbitrary <see cref="IEnumerable{T}"/> are unique.</summary>
   public static bool AreKeysUnique<TItem, TKey>(
      IEnumerable<TItem> items,
      Func<TItem, TKey> keySelector,
      IEqualityComparer<TKey>? comparer = null)
   {
      if (items is TItem[] array)
      {
         return AreKeysUnique((ReadOnlySpan<TItem>)array, keySelector, comparer);
      }

      if (items is IReadOnlyList<TItem> list)
      {
         return AreKeysUnique(list, keySelector, comparer);
      }

      var seen = new HashSet<TKey>(comparer ?? EqualityComparer<TKey>.Default);

      foreach (var item in items)
      {
         if (item is null)
         {
            continue;
         }

         if (!seen.Add(keySelector(item)))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Determines whether <paramref name="items"/> has at least one element without materializing the sequence.</summary>
   public static bool HasAny<T>(IEnumerable<T> items)
   {
      if (items is ICollection<T> col)
      {
         return col.Count > 0;
      }

      if (items is IReadOnlyCollection<T> roCol)
      {
         return roCol.Count > 0;
      }

      if (items is ICollection nonGeneric)
      {
         return nonGeneric.Count > 0;
      }

      using var enumerator = items.GetEnumerator();
      return enumerator.MoveNext();
   }

   /// <summary>Counts elements in <paramref name="items"/> in O(1) whenever collection interfaces are implemented.</summary>
   public static int CountFast<T>(IEnumerable<T> items)
   {
      if (items is ICollection<T> col)
      {
         return col.Count;
      }

      if (items is IReadOnlyCollection<T> roCol)
      {
         return roCol.Count;
      }

      if (items is ICollection nonGeneric)
      {
         return nonGeneric.Count;
      }

      var count = 0;

      using var enumerator = items.GetEnumerator();

      while (enumerator.MoveNext())
      {
         count++;
      }

      return count;
   }
}
