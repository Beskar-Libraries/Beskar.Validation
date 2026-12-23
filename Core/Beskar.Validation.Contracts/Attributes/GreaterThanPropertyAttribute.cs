namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Cross-field rule requiring this property to be strictly greater than <see cref="OtherProperty"/> (for example <c>EndDate &gt; StartDate</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class GreaterThanPropertyAttribute(string otherProperty) : ValidationRuleAttribute
{
   /// <summary>Name of the sibling property to compare against.</summary>
   public string OtherProperty { get; } = otherProperty;
}
