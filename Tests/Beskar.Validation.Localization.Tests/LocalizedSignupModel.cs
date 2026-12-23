using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Localization.Tests;

[Validate]
public sealed partial record LocalizedSignupModel(
   [Required, Email] string Email,
   [EqualToProperty(nameof(Email))] string ConfirmEmail,
   [MinLength(1)] string Tag,
   [MinLength(4)] string DisplayName,
   [MinLength(5)] string Slug,
   [Range(1, 500)] int Seats,
   [Pattern("^[A-Z]+$")] string UnmappedCode);
