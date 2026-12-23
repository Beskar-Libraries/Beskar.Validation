using System.Text.RegularExpressions;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates a string against a compile-time syntax-checked regular expression with mandatory ReDoS timeout protection.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class PatternAttribute(string pattern) : ValidationRuleAttribute
{
   /// <summary>Regular expression pattern validated at compile time.</summary>
   public string Pattern { get; } = pattern;

   /// <summary>Regex evaluation options (defaults to <see cref="RegexOptions.CultureInvariant"/>).</summary>
   public RegexOptions Options { get; init; } = RegexOptions.CultureInvariant;

   /// <summary>ReDoS safety timeout in milliseconds (defaults to 250 ms; must be greater than 0).</summary>
   public int TimeoutMilliseconds { get; init; } = 250;
}
