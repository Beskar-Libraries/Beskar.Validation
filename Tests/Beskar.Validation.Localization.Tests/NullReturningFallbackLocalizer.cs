using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Localization.Tests;

public sealed class NullReturningFallbackLocalizer : IValidationLocalizer
{
   public string Format(string language, string code, string defaultMessage, in ValidationMessageArgs args)
      => null!;
}
