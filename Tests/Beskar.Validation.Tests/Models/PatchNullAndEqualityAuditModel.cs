using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class PatchNullAndEqualityAuditModel
{
   [DisallowExplicitNull(RuleSet = "Strict")]
   public Patch<string> NonNullableWithScopedRule { get; init; }

   [NotNull(RuleSet = "Create", Code = "create.null")]
   [DisallowExplicitNull(RuleSet = "Update", Code = "update.null")]
   public Patch<string?> MultiScopedNullable { get; init; }

   public string? Secret { get; init; }

   [AllowExplicitNull]
   [EqualToProperty(nameof(Secret))]
   public Patch<string?> ConfirmSecret { get; init; }
}
