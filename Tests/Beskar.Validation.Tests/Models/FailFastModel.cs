using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate(DefaultFailureMode = ValidationFailureMode.FailFast)]
public sealed partial record FailFastModel(
   [Required] string First,
   [Required] string Second,
   [Required] string Third);
