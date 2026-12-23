namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Cross-field rule requiring this property to be populated whenever <see cref="OtherProperty"/> equals <see cref="ExpectedValue"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class RequiredIfAttribute(string otherProperty, object? expectedValue = null) : ValidationRuleAttribute
{
   /// <summary>Name of the condition property on the declaring type.</summary>
   public string OtherProperty { get; } = otherProperty;

   /// <summary>Target value triggering the requirement (when omitted on a <see cref="bool"/> property, defaults to <see langword="true"/>).</summary>
   public object? ExpectedValue { get; } = expectedValue;

   /// <summary>When <see langword="true"/>, allows whitespace-only strings.</summary>
   public bool AllowWhitespace { get; init; }
}
