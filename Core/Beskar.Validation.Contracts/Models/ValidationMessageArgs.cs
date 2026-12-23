namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Allocation-free parameter payload passed by reference to <c>IValidationLocalizer</c>.
/// </summary>
public readonly record struct ValidationMessageArgs(
   string PropertyPath,
   string PropertyName,
   string? Min = null,
   string? Max = null,
   string? Target = null,
   string? Extra = null);
