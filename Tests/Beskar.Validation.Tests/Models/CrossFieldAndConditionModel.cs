using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
[MutuallyExclusive(nameof(TaxId), nameof(PassportNumber))]
[AtLeastOneRequired(nameof(Email), nameof(Phone))]
[AllOrNone(nameof(CardLast4), nameof(CardExpiry))]
[CustomRule(nameof(CheckBusinessPolicy), Code = "policy.invalid", Message = "Business policy check failed.")]
public sealed partial class CrossFieldAndConditionModel
{
   public bool IsCompany { get; set; }

   public bool IsFreeTier { get; set; }

   public bool EnforceStrictPassword { get; set; }

   [Sensitive, MinLength(8, When = nameof(EnforceStrictPassword))]
   public string? Password { get; set; }

   [Sensitive, EqualToProperty(nameof(Password))]
   public string? ConfirmPassword { get; set; }

   [Sensitive, NotEqualToProperty(nameof(Password))]
   public string? OldPassword { get; set; }

   public int MinBudget { get; set; }

   [GreaterThanOrEqualToProperty(nameof(MinBudget))]
   public int MaxBudget { get; set; }

   public DateOnly StartDate { get; set; }

   [GreaterThanProperty(nameof(StartDate))]
   public DateOnly EndDate { get; set; }

   [RequiredIf(nameof(IsCompany), true)]
   public string? CompanyName { get; set; }

   [RequiredUnless(nameof(IsFreeTier), true)]
   public string? BillingPlan { get; set; }

   [ProhibitedIf(nameof(IsFreeTier), true)]
   public string? EnterpriseKey { get; set; }

   public string? TaxId { get; set; }

   public string? PassportNumber { get; set; }

   [Email]
   public string? Email { get; set; }

   [PhoneNumber]
   public string? Phone { get; set; }

   public string? CardLast4 { get; set; }

   public string? CardExpiry { get; set; }

   [MinLength(10, RuleSet = "Strict", Severity = ValidationSeverity.Warning)]
   public string? Notes { get; set; }

   [CustomRule(nameof(IsValidPromo), Code = "promo.bad", Message = "Promo must start with VIP.")]
   public string? PromoCode { get; set; }

   public bool IsPolicyEnabled { get; set; } = true;

   private bool CheckBusinessPolicy()
      => IsPolicyEnabled;

   private static bool IsValidPromo(string code)
      => code.StartsWith("VIP", StringComparison.Ordinal);
}
