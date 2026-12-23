using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Tri-state presence discriminator for <c>Optional&lt;T&gt;</c> and <c>Patch&lt;T&gt;</c> values.
/// </summary>
[FastEnum]
public enum OptionalState : byte
{
   /// <summary>The field was omitted from the payload or left unset.</summary>
   Omitted = 0,

   /// <summary>The field was explicitly provided with a <see langword="null"/> value.</summary>
   Null = 1,

   /// <summary>The field was explicitly provided with a non-null value.</summary>
   Value = 2
}
