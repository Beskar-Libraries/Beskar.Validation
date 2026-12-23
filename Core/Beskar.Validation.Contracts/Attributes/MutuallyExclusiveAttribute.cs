namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Type-level cross-field rule requiring at most one of <see cref="Properties"/> to be populated.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = true)]
public sealed class MutuallyExclusiveAttribute(params string[] properties) : ValidationRuleAttribute
{
   /// <summary>Names of mutually exclusive properties on the declaring type.</summary>
   public string[] Properties { get; } = properties;
}
