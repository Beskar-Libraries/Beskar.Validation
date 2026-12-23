namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Requires a property or field to be present and non-empty (non-null, non-whitespace string, non-empty GUID or <c>[TypeSafeId]</c>, non-omitted <c>Patch&lt;T&gt;</c>/<c>Optional&lt;T&gt;</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class RequiredAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, allows whitespace-only strings as long as length &gt; 0.</summary>
   public bool AllowWhitespace { get; init; }
}
