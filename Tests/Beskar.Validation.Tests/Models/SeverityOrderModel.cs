using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class SeverityOrderModel
{
   [MinLength(10, Severity = ValidationSeverity.Info)]
   public string InfoFirst { get; init; } = string.Empty;

   [MinLength(5, Severity = ValidationSeverity.Warning)]
   public string WarningSecond { get; init; } = string.Empty;

   [Required]
   public string ErrorThird { get; init; } = string.Empty;
}
