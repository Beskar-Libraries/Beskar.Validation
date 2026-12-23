namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Rejects control characters (including CR, LF, NUL, and C0/C1 control codes) to defend against header and log injection.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class NoControlCharsAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, allows horizontal tabs (<c>\t</c>).</summary>
   public bool AllowTab { get; init; }

   /// <summary>When <see langword="true"/>, allows line breaks (<c>\r</c> and <c>\n</c>).</summary>
   public bool AllowNewLines { get; init; }
}
