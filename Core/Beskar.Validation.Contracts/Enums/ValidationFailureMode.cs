using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Controls whether validation collects every violation or stops early on failure.
/// </summary>
[FastEnum]
public enum ValidationFailureMode : byte
{
   /// <summary>Evaluates all rules up to <c>MaxErrors</c> and collects every violation.</summary>
   CollectAll = 0,

   /// <summary>Stops validation immediately after the first blocking error.</summary>
   FailFast = 1,

   /// <summary>Stops evaluating remaining rules for a member after its first error, then continues to the next member.</summary>
   FailFastPerMember = 2
}
