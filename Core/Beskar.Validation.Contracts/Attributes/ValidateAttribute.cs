using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Marks a <see langword="partial"/> class, struct, record, or record struct for compile-time zero-allocation validator generation.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class ValidateAttribute : Attribute
{
   /// <summary>Default failure mode used when callers invoke parameterless <c>Validate()</c> (defaults to <see cref="ValidationFailureMode.CollectAll"/>).</summary>
   public ValidationFailureMode DefaultFailureMode { get; init; } = ValidationFailureMode.CollectAll;

   /// <summary>When <see langword="true"/> (default), automatically validates nested properties whose types implement <c>IBeskarValidatable</c> unless marked <see cref="SkipValidationAttribute"/>.</summary>
   public bool AutoValidateNested { get; init; } = true;

   /// <summary>When <see langword="true"/> (default), registers a closed-generic <c>IValidator&lt;T&gt;</c> in generated DI registration methods.</summary>
   public bool RegisterInDi { get; init; } = true;

   /// <summary>When <see langword="true"/> (default), honors <c>[JsonPropertyName]</c> for emitted error paths when <see cref="ValidationNameAttribute"/> is not specified.</summary>
   public bool UseJsonPropertyNames { get; init; }
}
