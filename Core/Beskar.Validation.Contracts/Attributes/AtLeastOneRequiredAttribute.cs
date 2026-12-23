namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Type-level cross-field rule requiring at least one of <see cref="Properties"/> to be populated.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = true)]
public sealed class AtLeastOneRequiredAttribute(params string[] properties) : ValidationRuleAttribute
{
   /// <summary>Names of properties where at least one must be supplied.</summary>
   public string[] Properties { get; } = properties;
}
