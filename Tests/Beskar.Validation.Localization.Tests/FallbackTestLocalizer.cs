using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Localization.Tests;

public sealed class FallbackTestLocalizer : IValidationLocalizer
{
   public string Format(string language, string code, string defaultMessage, in ValidationMessageArgs args)
      => $"FALLBACK[{language}|{code}|{args.PropertyName}]";
}
