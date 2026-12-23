namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Cross-field rule requiring this property to differ from another property on the same model (for example <c>NewPassword</c> differing from <c>CurrentPassword</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class NotEqualToPropertyAttribute(string otherProperty) : ValidationRuleAttribute
{
   /// <summary>Name of the sibling property to compare against.</summary>
   public string OtherProperty { get; } = otherProperty;

   /// <summary>When <see langword="true"/>, compares strings using <see cref="StringComparison.OrdinalIgnoreCase"/>.</summary>
   public bool IgnoreCase { get; init; }
}
