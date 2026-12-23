namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Configures the generated module prefix used for assembly-wide DI and JSON converter registration helpers.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class ValidationModuleAttribute(string moduleName) : Attribute
{
   /// <summary>Identifier prefix for generated <c>Add&lt;ModuleName&gt;Validators</c> and <c>Add&lt;ModuleName&gt;ValidationJsonConverters</c> methods.</summary>
   public string ModuleName { get; } = moduleName;
}
