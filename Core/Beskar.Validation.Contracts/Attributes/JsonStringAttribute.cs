namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that a string is well-formed JSON using a zero-allocation <c>Utf8JsonReader</c> pass.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class JsonStringAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, requires the JSON root value to be an object (<c>{...}</c>).</summary>
   public bool RequireObject { get; init; }

   /// <summary>Maximum allowed JSON nesting depth (defaults to 32).</summary>
   public int MaxDepth { get; init; } = 32;
}
