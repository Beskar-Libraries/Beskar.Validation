namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Invokes a compile-time verified custom method on the declaring type (<c>bool Check()</c>, <c>bool Check(TValue)</c>, or <c>void Check(ref ValidationContext)</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true, Inherited = true)]
public sealed class CustomRuleAttribute(string methodName) : ValidationRuleAttribute
{
   /// <summary>Name of the instance or static method on the declaring type.</summary>
   public string MethodName { get; } = methodName;
}
