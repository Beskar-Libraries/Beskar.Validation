namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Allocation-free span matcher evaluating comma-separated and wildcard (<c>"*"</c>) rule sets.
/// </summary>
internal static class ValidationRuleSetMatcher
{
   public static bool Matches(string? activeRuleSet, string? ruleSet)
   {
      if (string.IsNullOrWhiteSpace(ruleSet))
      {
         return true;
      }

      if (string.IsNullOrWhiteSpace(activeRuleSet))
      {
         return false;
      }

      var activeSpan = activeRuleSet.AsSpan().Trim();

      if (activeSpan.SequenceEqual("*".AsSpan()))
      {
         return true;
      }

      var ruleSpan = ruleSet.AsSpan();
      var rStart = 0;

      while (rStart <= ruleSpan.Length)
      {
         var rComma = ruleSpan[rStart..].IndexOf(',');
         var rToken = (rComma < 0 ? ruleSpan[rStart..] : ruleSpan.Slice(rStart, rComma)).Trim();

         if (!rToken.IsEmpty && ActiveContainsRuleSet(activeSpan, rToken))
         {
            return true;
         }

         if (rComma < 0)
         {
            break;
         }

         rStart += rComma + 1;
      }

      return false;
   }

   private static bool ActiveContainsRuleSet(ReadOnlySpan<char> activeSpan, ReadOnlySpan<char> target)
   {
      var aStart = 0;

      while (aStart <= activeSpan.Length)
      {
         var aComma = activeSpan[aStart..].IndexOf(',');
         var aToken = (aComma < 0 ? activeSpan[aStart..] : activeSpan.Slice(aStart, aComma)).Trim();

         if (aToken.Equals(target, StringComparison.OrdinalIgnoreCase) || aToken.SequenceEqual("*".AsSpan()))
         {
            return true;
         }

         if (aComma < 0)
         {
            break;
         }

         aStart += aComma + 1;
      }

      return false;
   }
}
