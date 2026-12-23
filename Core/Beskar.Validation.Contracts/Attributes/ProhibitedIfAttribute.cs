namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Cross-field rule forbidding this property from being populated whenever <see cref="OtherProperty"/> equals <see cref="ExpectedValue"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class ProhibitedIfAttribute(string otherProperty, object? expectedValue = null) : ValidationRuleAttribute
{
   /// <summary>Name of the condition property on the declaring type.</summary>
   public string OtherProperty { get; } = otherProperty;

   /// <summary>Target value prohibiting this property (when omitted on a <see cref="bool"/> property, defaults to <see langword="true"/>).</summary>
   public object? ExpectedValue { get; } = expectedValue;
}
