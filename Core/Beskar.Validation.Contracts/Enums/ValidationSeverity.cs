using Beskar.Memory.Code.EnumGenerator.Attributes;

namespace Beskar.Validation.Contracts.Enums;

/// <summary>
/// Severity level assigned to a recorded validation diagnostic.
/// </summary>
[FastEnum]
public enum ValidationSeverity : byte
{
   /// <summary>A blocking validation failure that marks the model invalid.</summary>
   Error = 0,

   /// <summary>A non-blocking validation warning unless warnings are promoted to errors.</summary>
   Warning = 1,

   /// <summary>An informational diagnostic entry.</summary>
   Info = 2
}
