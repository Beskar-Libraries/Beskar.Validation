using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Tests.Models;

[Validate]
[AtLeastOneRequired(nameof(Email), nameof(Phone))]
[MutuallyExclusive(nameof(CouponCode), nameof(PartnerCode))]
[AllOrNone(nameof(CardToken), nameof(CardLast4))]
public sealed partial class CrossFieldAndCustomComprehensiveModel
{
   public bool RequireReason;

   public bool IsEnterprise { get; init; }

   public string? Email { get; init; } = "user@beskar.dev";

   public string? Phone { get; init; }

   public string? CouponCode { get; init; }

   public string? PartnerCode { get; init; }

   public string? CardToken { get; init; }

   public string? CardLast4 { get; init; }

   public int MinValue { get; init; } = 10;

   [GreaterThanProperty(nameof(MinValue))]
   public int StrictMax { get; init; } = 20;

   [GreaterThanOrEqualToProperty(nameof(MinValue))]
   public int InclusiveMax { get; init; } = 10;

   [LessThanProperty(nameof(StrictMax))]
   public int StrictUnder { get; init; } = 15;

   [LessThanOrEqualToProperty(nameof(StrictMax))]
   public int InclusiveUnder { get; init; } = 20;

   public string Password { get; init; } = "secret123";

   [EqualToProperty(nameof(Password))]
   public string ConfirmPassword { get; init; } = "secret123";

   [NotEqualToProperty(nameof(Password))]
   public string OldPassword { get; init; } = "previous123";

   [RequiredIf(nameof(IsEnterprise), true)]
   public string? CompanyName { get; init; }

   [RequiredUnless(nameof(IsEnterprise), true)]
   public string? PersonalPlan { get; init; } = "Starter";

   [ProhibitedIf(nameof(IsEnterprise), true)]
   public string? FreeTrialCode { get; init; }

   [Required(When = nameof(RequireReason))]
   public string? Reason { get; init; }

   [MinLength(4, Unless = nameof(ShouldSkipAlias))]
   public string? Alias { get; init; } = "ab";

   public bool SkipAliasFlag { get; init; } = true;

   [CustomRule(nameof(CheckContextRule))]
   [CustomRule(nameof(CheckParameterlessBool), Code = "custom.paramless", Message = "Parameterless check failed.")]
   [CustomRule(nameof(CheckValueBool), Code = "custom.value", Message = "Value check failed.")]
   public string CustomTag { get; init; } = "OK-1";

   private bool ShouldSkipAlias()
      => SkipAliasFlag;

   private void CheckContextRule(ref ValidationContext context)
   {
      if (CustomTag == "CTX-FAIL")
      {
         context.AddError(nameof(CustomTag), "custom.ctx", "Context custom check failed.");
      }
   }

   private bool CheckParameterlessBool()
      => CustomTag != "PARAMLESS-FAIL";

   private bool CheckValueBool(string value)
      => value != "VALUE-FAIL";
}
