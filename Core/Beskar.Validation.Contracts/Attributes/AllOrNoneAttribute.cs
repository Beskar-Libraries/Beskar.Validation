namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Type-level cross-field rule requiring either every property in <see cref="Properties"/> to be populated or none of them.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = true)]
public sealed class AllOrNoneAttribute(params string[] properties) : ValidationRuleAttribute
{
   /// <summary>Names of properties that must be supplied together or all omitted.</summary>
   public string[] Properties { get; } = properties;
}
