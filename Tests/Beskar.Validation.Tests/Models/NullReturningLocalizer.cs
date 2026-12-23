using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

public sealed class NullReturningLocalizer : IValidationLocalizer
{
   public string Format(string language, string code, string defaultMessage, in ValidationMessageArgs args)
      => null!;
}
