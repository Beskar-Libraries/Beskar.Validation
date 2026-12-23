namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Cross-field rule requiring this property to equal another property on the same model (for example <c>ConfirmPassword</c> matching <c>Password</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class EqualToPropertyAttribute(string otherProperty) : ValidationRuleAttribute
{
   /// <summary>Name of the sibling property to compare against.</summary>
   public string OtherProperty { get; } = otherProperty;

   /// <summary>When <see langword="true"/>, compares strings using <see cref="StringComparison.OrdinalIgnoreCase"/>.</summary>
   public bool IgnoreCase { get; init; }
}
