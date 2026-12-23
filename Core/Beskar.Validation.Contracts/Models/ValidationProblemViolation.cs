namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Structured RFC 9457 violation item attached to <see cref="ValidationProblemDetails"/>.
/// </summary>
public readonly record struct ValidationProblemViolation(
   string Field,
   string Code,
   string Message,
   string Severity);
