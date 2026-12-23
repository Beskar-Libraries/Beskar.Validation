using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class RuleSetAndWarningModel
{
   [Required(RuleSet = "Create,Strict")]
   public string? StrictField { get; init; }

   [MinLength(5, Severity = ValidationSeverity.Warning)]
   public string? SoftNote { get; init; }

   [MinLength(10, Severity = ValidationSeverity.Info)]
   public string? InfoNote { get; init; }
}
