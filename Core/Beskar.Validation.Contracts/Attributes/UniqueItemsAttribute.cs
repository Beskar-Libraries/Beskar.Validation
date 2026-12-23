namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Validates that all elements in a collection (or values of <see cref="KeyProperty"/> on each element) are unique.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class UniqueItemsAttribute : ValidationRuleAttribute
{
   /// <summary>Optional property name on the element type used as the uniqueness key (for example <c>nameof(OrderLine.Sku)</c>).</summary>
   public string? KeyProperty { get; init; }

   /// <summary>When <see langword="true"/>, compares string elements or string keys using <see cref="StringComparison.OrdinalIgnoreCase"/>.</summary>
   public bool IgnoreCase { get; init; }
}
