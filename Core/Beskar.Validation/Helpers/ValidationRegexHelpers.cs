using System.Text.RegularExpressions;

namespace Beskar.Validation.Helpers;

/// <summary>
/// ReDoS-hardened regular expression execution helper that converts match timeouts into clean fail-closed outcomes.
/// </summary>
public static class ValidationRegexHelpers
{
   /// <summary>Evaluates <paramref name="regex"/> against <paramref name="input"/> and outputs <paramref name="timedOut"/> when the ReDoS timeout expires.</summary>
   public static bool SafeIsMatch(Regex regex, ReadOnlySpan<char> input, out bool timedOut)
   {
      try
      {
         timedOut = false;
         return regex.IsMatch(input);
      }
      catch (RegexMatchTimeoutException)
      {
         timedOut = true;
         return false;
      }
   }
}
