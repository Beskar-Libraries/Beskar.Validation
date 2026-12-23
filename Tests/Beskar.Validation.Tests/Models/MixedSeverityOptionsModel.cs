using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class MixedSeverityOptionsModel
{
   [Required(Severity = ValidationSeverity.Info, Code = "info.hint", Message = "Advisory hint.")]
   public string? Hint { get; set; }

   [Required(Severity = ValidationSeverity.Warning, Code = "warn.note", Message = "Advisory warning.")]
   public string? Note { get; set; }

   [Required(RuleSet = "Strict")]
   public string? StrictSecret { get; set; }

   [Range(1, 10)]
   public int Count { get; set; }
}
