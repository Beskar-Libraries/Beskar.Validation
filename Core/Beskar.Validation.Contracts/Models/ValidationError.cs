using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Immutable single validation finding produced during synchronous or asynchronous validation.
/// </summary>
public readonly record struct ValidationError(
   string PropertyPath,
   string Code,
   string Message,
   ValidationSeverity Severity = ValidationSeverity.Error,
   string? AttemptedValue = null,
   string? RuleSet = null);
