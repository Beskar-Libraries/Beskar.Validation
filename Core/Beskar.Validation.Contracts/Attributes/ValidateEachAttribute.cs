namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates every element (or dictionary value/key) of a collection, pushing indexed <c>[i]</c> or keyed <c>[key]</c> path segments without happy-path allocation.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ValidateEachAttribute : ValidationRuleAttribute
{
   /// <summary>When <see langword="true"/>, rejects null elements inside the collection.</summary>
   public bool DisallowNullItems { get; init; }
}
