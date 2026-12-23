using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Example.Localization;

[Validate]
public sealed partial record CreateSubscriptionRequest(
   [Required, Email] string Email,
   [MinLength(1)] string Tag,
   [MinLength(4)] string DisplayName,
   [MinLength(5)] string WorkspaceSlug,
   [Range(1, 500)] int SeatCount,
   [MinAge(18)] DateOnly BirthDate);
