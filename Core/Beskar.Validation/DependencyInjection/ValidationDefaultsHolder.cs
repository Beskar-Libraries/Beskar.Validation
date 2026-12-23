using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.DependencyInjection;

/// <summary>
/// Internal singleton container wrapping default <see cref="ValidationOptions"/> without value-type DI boxing issues.
/// </summary>
internal sealed class ValidationDefaultsHolder(ValidationOptions options)
{
   /// <summary>Configured default validation options.</summary>
   public ValidationOptions Options { get; } = options;
}
