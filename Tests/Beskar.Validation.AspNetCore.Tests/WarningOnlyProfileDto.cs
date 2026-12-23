using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.AspNetCore.Tests;

[Validate]
public sealed partial class WarningOnlyProfileDto
{
   [MinLength(5, Severity = ValidationSeverity.Warning, Code = "profile.short_note")]
   public string Note { get; init; } = string.Empty;

   [Required(RuleSet = "Strict")]
   public string? StrictCode { get; init; }
}
