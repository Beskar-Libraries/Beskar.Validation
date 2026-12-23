using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Localizes validation messages using canonical error codes and zero-allocation parameter arguments.
/// </summary>
public interface IValidationLocalizer
{
   /// <summary>Formats a localized message for <paramref name="code"/> in <paramref name="language"/>, falling back to <paramref name="defaultMessage"/>.</summary>
   public string Format(string language, string code, string defaultMessage, in ValidationMessageArgs args);
}
