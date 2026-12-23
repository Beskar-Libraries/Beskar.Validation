namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Cross-field rule requiring this property to be less than or equal to <see cref="OtherProperty"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class LessThanOrEqualToPropertyAttribute(string otherProperty) : ValidationRuleAttribute
{
   /// <summary>Name of the sibling property to compare against.</summary>
   public string OtherProperty { get; } = otherProperty;
}
