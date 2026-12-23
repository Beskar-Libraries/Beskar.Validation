using System.Globalization;
using System.Text;
using Beskar.Validation.Generator.Helpers.Code;
using Beskar.Validation.Generator.Models;

namespace Beskar.Validation.Generator.Rendering;

internal sealed partial class TypeValidatorRenderer
{
   private void EmitMemberValidation(ref CodeTextWriter writer, in ValidatedMemberSpec member, int memberIndex)
   {
      writer.WriteLine("if (context.ShouldStop)");
      writer.OpenBody();
      writer.WriteLine("return;");
      writer.CloseBody();
      writer.WriteLine();

      writer.WriteLine("context.BeginMember();");
      writer.OpenBody();

      var displayEsc = ValidationGenerator.EscapeString(member.DisplayName);
      var rawVar = "__raw" + memberIndex.ToString(CultureInfo.InvariantCulture);
      writer.WriteLineInterpolated($"var {rawVar} = instance.{ValidationGenerator.EscapeIdentifier(member.MemberName)};");

      var rules = member.Rules.Array;

      if (member.WrapperKind != WrapperKindSpec.None)
      {
         EmitWrappedMemberRules(ref writer, in member, rawVar, displayEsc, memberIndex);
      }
      else
      {
         EmitDirectMemberRules(ref writer, in member, rawVar, displayEsc, memberIndex);
      }

      writer.CloseBody();
      writer.WriteLine();
   }

   private void EmitWrappedMemberRules(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      string rawVar,
      string displayEsc,
      int memberIndex)
   {
      var rules = member.Rules.Array;
      var explicitDisallowNullRules = new List<ValidationRuleSpec>();
      var equalityRules = new List<ValidationRuleSpec>();
      var hasUnconditionalRequired = false;
      var hasUnconditionalDisallowNull = false;

      for (var i = 0; i < rules.Length; i++)
      {
         ref readonly var r = ref rules[i];

         if (r.Kind is ValidationRuleKindSpec.Required
            or ValidationRuleKindSpec.MustBeSpecified
            or ValidationRuleKindSpec.RequiredIf
            or ValidationRuleKindSpec.RequiredUnless
            or ValidationRuleKindSpec.ProhibitedIf)
         {
            if (r.Kind == ValidationRuleKindSpec.Required
               && string.IsNullOrEmpty(r.RuleSet)
               && !r.WhenCondition.HasValue
               && !r.UnlessCondition.HasValue)
            {
               hasUnconditionalRequired = true;
            }

            EmitWrapperPresenceRule(ref writer, in member, in r, rawVar, displayEsc);
         }
         else if (r.Kind is ValidationRuleKindSpec.DisallowExplicitNull or ValidationRuleKindSpec.NotNull)
         {
            explicitDisallowNullRules.Add(r);

            if (string.IsNullOrEmpty(r.RuleSet)
               && !r.WhenCondition.HasValue
               && !r.UnlessCondition.HasValue)
            {
               hasUnconditionalDisallowNull = true;
            }
         }
         else if (r.Kind is ValidationRuleKindSpec.EqualToProperty or ValidationRuleKindSpec.NotEqualToProperty)
         {
            equalityRules.Add(r);
         }
      }

      var needsImplicitNonNullableNullCheck = !hasUnconditionalRequired
         && !hasUnconditionalDisallowNull
         && !member.AllowExplicitNull
         && member.NullableKind is NullableKindSpec.NonNullableValue or NullableKindSpec.NonNullableRef;

      writer.WriteLineInterpolated($"if (!context.ShouldStopMember && {rawVar}.IsNull)");
      writer.OpenBody();

      if (explicitDisallowNullRules.Count > 0)
      {
         var nullHandledVar = $"__nullHandled{memberIndex.ToString(CultureInfo.InvariantCulture)}";

         if (needsImplicitNonNullableNullCheck)
         {
            writer.WriteLineInterpolated($"var {nullHandledVar} = false;");
         }

         for (var i = 0; i < explicitDisallowNullRules.Count; i++)
         {
            var r = explicitDisallowNullRules[i];
            writer.WriteLine("if (!context.ShouldStopMember)");
            writer.OpenBody();
            OpenRuleGuards(ref writer, in r);
            EmitAddError(
               ref writer,
               displayEsc,
               r.Code ?? "validation.patch.null_not_allowed",
               r.Message ?? $"{member.DisplayName} cannot be explicitly null.",
               r.Severity,
               r.RuleSet,
               "\"null\"",
               member.IsSensitive);

            if (needsImplicitNonNullableNullCheck)
            {
               writer.WriteLineInterpolated($"{nullHandledVar} = true;");
            }

            CloseRuleGuards(ref writer, in r);
            writer.CloseBody();
         }

         if (needsImplicitNonNullableNullCheck)
         {
            writer.WriteLineInterpolated($"if (!{nullHandledVar} && !context.ShouldStopMember)");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               "validation.patch.null_not_allowed",
               $"{member.DisplayName} cannot be explicitly null.",
               0,
               null,
               "\"null\"",
               member.IsSensitive);
            writer.CloseBody();
         }
      }
      else if (needsImplicitNonNullableNullCheck)
      {
         EmitAddError(
            ref writer,
            displayEsc,
            "validation.patch.null_not_allowed",
            $"{member.DisplayName} cannot be explicitly null.",
            0,
            null,
            "\"null\"",
            member.IsSensitive);
      }

      writer.CloseBody();

      if (equalityRules.Count > 0)
      {
         writer.WriteLineInterpolated($"if (!context.ShouldStopMember && !{rawVar}.IsOmitted)");
         writer.OpenBody();

         for (var i = 0; i < equalityRules.Count; i++)
         {
            var eqRule = equalityRules[i];
            writer.WriteLine("if (!context.ShouldStopMember)");
            writer.OpenBody();
            OpenRuleGuards(ref writer, in eqRule);
            EmitWrappedEqualityRule(ref writer, in member, in eqRule, rawVar, displayEsc);
            CloseRuleGuards(ref writer, in eqRule);
            writer.CloseBody();
         }

         writer.CloseBody();
      }

      writer.WriteLineInterpolated($"if (!context.ShouldStopMember && {rawVar}.HasValue)");
      writer.OpenBody();

      var valVar = "__val" + memberIndex.ToString(CultureInfo.InvariantCulture);

      if (member.NullableKind == NullableKindSpec.NullableValue)
      {
         writer.WriteLineInterpolated($"var __nullable{memberIndex.ToString(CultureInfo.InvariantCulture)} = {rawVar}.Value;");
         writer.WriteLineInterpolated($"if (__nullable{memberIndex.ToString(CultureInfo.InvariantCulture)}.HasValue)");
         writer.OpenBody();
         writer.WriteLineInterpolated($"var {valVar} = __nullable{memberIndex.ToString(CultureInfo.InvariantCulture)}.Value;");
         EmitUnwrappedValueRules(ref writer, in member, valVar, displayEsc, memberIndex, includeRequiredInnerCheck: true);
         writer.CloseBody();
      }
      else
      {
         writer.WriteLineInterpolated($"var {valVar} = {rawVar}.Value;");

         if (member.NullableKind is NullableKindSpec.NullableRef or NullableKindSpec.ObliviousRef or NullableKindSpec.NonNullableRef)
         {
            writer.WriteLineInterpolated($"if ({valVar} is not null)");
            writer.OpenBody();
            EmitUnwrappedValueRules(ref writer, in member, valVar, displayEsc, memberIndex, includeRequiredInnerCheck: true);
            writer.CloseBody();
         }
         else
         {
            EmitUnwrappedValueRules(ref writer, in member, valVar, displayEsc, memberIndex, includeRequiredInnerCheck: true);
         }
      }

      writer.CloseBody();
   }

   private void EmitDirectMemberRules(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      string rawVar,
      string displayEsc,
      int memberIndex)
   {
      var rules = member.Rules.Array;

      for (var i = 0; i < rules.Length; i++)
      {
         ref readonly var r = ref rules[i];

         if (r.Kind is ValidationRuleKindSpec.Required
            or ValidationRuleKindSpec.NotNull
            or ValidationRuleKindSpec.DisallowExplicitNull
            or ValidationRuleKindSpec.RequiredIf
            or ValidationRuleKindSpec.RequiredUnless
            or ValidationRuleKindSpec.ProhibitedIf
            or ValidationRuleKindSpec.EqualToProperty
            or ValidationRuleKindSpec.NotEqualToProperty)
         {
            EmitDirectTopRule(ref writer, in member, in r, rawVar, displayEsc);
         }
      }

      var valVar = "__val" + memberIndex.ToString(CultureInfo.InvariantCulture);

      if (member.NullableKind == NullableKindSpec.NullableValue)
      {
         writer.WriteLineInterpolated($"if (!context.ShouldStopMember && {rawVar}.HasValue)");
         writer.OpenBody();
         writer.WriteLineInterpolated($"var {valVar} = {rawVar}.Value;");
         EmitUnwrappedValueRules(ref writer, in member, valVar, displayEsc, memberIndex, includeRequiredInnerCheck: false);
         writer.CloseBody();
      }
      else if (member.NullableKind is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef)
      {
         writer.WriteLineInterpolated($"if (!context.ShouldStopMember && {rawVar} is not null)");
         writer.OpenBody();
         writer.WriteLineInterpolated($"var {valVar} = {rawVar};");
         EmitUnwrappedValueRules(ref writer, in member, valVar, displayEsc, memberIndex, includeRequiredInnerCheck: false);
         writer.CloseBody();
      }
      else
      {
         writer.WriteLine("if (!context.ShouldStopMember)");
         writer.OpenBody();
         EmitUnwrappedValueRules(ref writer, in member, rawVar, displayEsc, memberIndex, includeRequiredInnerCheck: false);
         writer.CloseBody();
      }
   }

   private void EmitWrapperPresenceRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string rawVar,
      string displayEsc)
   {
      writer.WriteLine("if (!context.ShouldStopMember)");
      writer.OpenBody();
      OpenRuleGuards(ref writer, in rule);

      switch (rule.Kind)
      {
         case ValidationRuleKindSpec.Required:
            writer.WriteLineInterpolated($"if (!{rawVar}.HasValue)");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.required",
               rule.Message ?? $"{member.DisplayName} is required.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive);
            writer.CloseBody();
            break;

         case ValidationRuleKindSpec.MustBeSpecified:
            writer.WriteLineInterpolated($"if ({rawVar}.IsOmitted)");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.patch.omitted",
               rule.Message ?? $"{member.DisplayName} must be explicitly specified.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive);
            writer.CloseBody();
            break;

         case ValidationRuleKindSpec.RequiredIf:
         case ValidationRuleKindSpec.RequiredUnless:
         {
            var condExpr = BuildPropertyConditionExpression(in rule);
            var trigger = rule.Kind == ValidationRuleKindSpec.RequiredIf ? condExpr : $"!({condExpr})";
            writer.WriteLineInterpolated($"if (({trigger}) && !({BuildPopulatedExpression(rawVar, member.WrapperKind, member.NullableKind, member.ValueCategory, rule.BoolArg1, member.TypeSafeIdUnderlyingTypeName)}))");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.required",
               rule.Message ?? $"{member.DisplayName} is required.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive,
               target: rule.TargetPropertyName);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.ProhibitedIf:
         {
            var condExpr = BuildPropertyConditionExpression(in rule);
            writer.WriteLineInterpolated($"if (({condExpr}) && ({BuildPopulatedExpression(rawVar, member.WrapperKind, member.NullableKind, member.ValueCategory, false, member.TypeSafeIdUnderlyingTypeName)}))");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.prohibited",
               rule.Message ?? $"{member.DisplayName} is prohibited when {rule.TargetPropertyName} has this value.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive,
               target: rule.TargetPropertyName);
            writer.CloseBody();
            break;
         }
      }

      CloseRuleGuards(ref writer, in rule);
      writer.CloseBody();
   }

   private void EmitDirectTopRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string rawVar,
      string displayEsc)
   {
      writer.WriteLine("if (!context.ShouldStopMember)");
      writer.OpenBody();
      OpenRuleGuards(ref writer, in rule);

      switch (rule.Kind)
      {
         case ValidationRuleKindSpec.Required:
         {
            var populated = BuildPopulatedExpression(rawVar, WrapperKindSpec.None, member.NullableKind, member.ValueCategory, rule.BoolArg1, member.TypeSafeIdUnderlyingTypeName);
            writer.WriteLineInterpolated($"if (!({populated}))");
            writer.OpenBody();
            var defaultCode = ValidationGenerator.IsTypeSafeIdCategory(member.ValueCategory)
               ? "validation.id.empty"
               : "validation.required";
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? defaultCode,
               rule.Message ?? $"{member.DisplayName} is required.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.NotNull:
         case ValidationRuleKindSpec.DisallowExplicitNull:
            if (member.NullableKind is NullableKindSpec.NullableValue or NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef)
            {
               writer.WriteLineInterpolated($"if ({rawVar} is null)");
               writer.OpenBody();
               EmitAddError(
                  ref writer,
                  displayEsc,
                  rule.Code ?? "validation.not_null",
                  rule.Message ?? $"{member.DisplayName} cannot be null.",
                  rule.Severity,
                  rule.RuleSet,
                  "\"null\"",
                  member.IsSensitive);
               writer.CloseBody();
            }

            break;

         case ValidationRuleKindSpec.RequiredIf:
         case ValidationRuleKindSpec.RequiredUnless:
         {
            var condExpr = BuildPropertyConditionExpression(in rule);
            var trigger = rule.Kind == ValidationRuleKindSpec.RequiredIf ? condExpr : $"!({condExpr})";
            var populated = BuildPopulatedExpression(rawVar, WrapperKindSpec.None, member.NullableKind, member.ValueCategory, rule.BoolArg1, member.TypeSafeIdUnderlyingTypeName);
            writer.WriteLineInterpolated($"if (({trigger}) && !({populated}))");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.required",
               rule.Message ?? $"{member.DisplayName} is required.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive,
               target: rule.TargetPropertyName);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.ProhibitedIf:
         {
            var condExpr = BuildPropertyConditionExpression(in rule);
            var populated = BuildPopulatedExpression(rawVar, WrapperKindSpec.None, member.NullableKind, member.ValueCategory, false, member.TypeSafeIdUnderlyingTypeName);
            writer.WriteLineInterpolated($"if (({condExpr}) && ({populated}))");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.prohibited",
               rule.Message ?? $"{member.DisplayName} is prohibited when {rule.TargetPropertyName} matches the condition.",
               rule.Severity,
               rule.RuleSet,
               null,
               member.IsSensitive,
               target: rule.TargetPropertyName);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.EqualToProperty:
         case ValidationRuleKindSpec.NotEqualToProperty:
         {
            EmitDirectEqualityRule(ref writer, in member, in rule, rawVar, displayEsc);
            break;
         }
      }

      CloseRuleGuards(ref writer, in rule);
      writer.CloseBody();
   }

   private void EmitUnwrappedValueRules(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      string valVar,
      string displayEsc,
      int memberIndex,
      bool includeRequiredInnerCheck)
   {
      var rules = member.Rules.Array;

      for (var i = 0; i < rules.Length; i++)
      {
         ref readonly var r = ref rules[i];

         if (r.Kind == ValidationRuleKindSpec.Required && includeRequiredInnerCheck)
         {
            writer.WriteLine("if (!context.ShouldStopMember)");
            writer.OpenBody();
            OpenRuleGuards(ref writer, in r);
            var populated = BuildNonNullEmptyCheck(valVar, member.ValueCategory, r.BoolArg1, member.TypeSafeIdUnderlyingTypeName);
            writer.WriteLineInterpolated($"if ({populated})");
            writer.OpenBody();
            var defCode = ValidationGenerator.IsTypeSafeIdCategory(member.ValueCategory)
               ? "validation.id.empty"
               : "validation.required";
            EmitAddError(
               ref writer,
               displayEsc,
               r.Code ?? defCode,
               r.Message ?? $"{member.DisplayName} is required.",
               r.Severity,
               r.RuleSet,
               null,
               member.IsSensitive);
            writer.CloseBody();
            CloseRuleGuards(ref writer, in r);
            writer.CloseBody();
            continue;
         }

         if (r.Kind is ValidationRuleKindSpec.Required
            or ValidationRuleKindSpec.NotNull
            or ValidationRuleKindSpec.MustBeSpecified
            or ValidationRuleKindSpec.DisallowExplicitNull
            or ValidationRuleKindSpec.RequiredIf
            or ValidationRuleKindSpec.RequiredUnless
            or ValidationRuleKindSpec.ProhibitedIf)
         {
            continue;
         }

         if (r.Kind is ValidationRuleKindSpec.EqualToProperty or ValidationRuleKindSpec.NotEqualToProperty)
         {
            continue;
         }

         EmitSingleValueRule(ref writer, in member, in r, valVar, displayEsc, memberIndex, i);
      }

      if (member.AutoValidateNested)
      {
         writer.WriteLine("if (!context.ShouldStopMember)");
         writer.OpenBody();
         writer.WriteLineInterpolated($"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.ValidateNested(in {valVar}, ref context, \"{displayEsc}\");");
         writer.CloseBody();
      }

      var customRules = member.CustomRules.Array;

      for (var i = 0; i < customRules.Length; i++)
      {
         EmitCustomRuleMethod(ref writer, in customRules[i], valVar, isMemberRule: true);
      }
   }

   private void EmitSingleValueRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string valVar,
      string displayEsc,
      int memberIndex,
      int ruleIndex)
   {
      writer.WriteLine("if (!context.ShouldStopMember)");
      writer.OpenBody();
      OpenRuleGuards(ref writer, in rule);

      var numExpr = ValidationGenerator.IsTypeSafeIdCategory(member.ValueCategory)
         ? $"{valVar}.Value"
         : valVar;

      switch (rule.Kind)
      {
         case ValidationRuleKindSpec.NotEmpty:
         {
            var isEmpty = BuildNonNullEmptyCheck(valVar, member.ValueCategory, rule.BoolArg1, member.TypeSafeIdUnderlyingTypeName);
            var defCode = ValidationGenerator.IsTypeSafeIdCategory(member.ValueCategory)
               ? "validation.id.empty"
               : "validation.not_empty";
            writer.WriteLineInterpolated($"if ({isEmpty})");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? defCode, rule.Message ?? $"{member.DisplayName} cannot be empty.", rule.Severity, rule.RuleSet, null, member.IsSensitive);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.NotDefault:
         {
            var eqDefault = $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({valVar}, default!)";
            writer.WriteLineInterpolated($"if ({eqDefault})");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.not_default", rule.Message ?? $"{member.DisplayName} cannot be the default value.", rule.Severity, rule.RuleSet, null, member.IsSensitive);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.Length:
         case ValidationRuleKindSpec.MinLength:
         case ValidationRuleKindSpec.MaxLength:
         case ValidationRuleKindSpec.ExactLength:
         {
            var lenVar = $"__len{memberIndex.ToString(CultureInfo.InvariantCulture)}_{ruleIndex.ToString(CultureInfo.InvariantCulture)}";
            var lenExpr = BuildLengthExpression(valVar, member.ValueCategory, (byte)rule.LongArg1);
            writer.WriteLineInterpolated($"var {lenVar} = {lenExpr};");

            string failCond;
            string defCode;
            string defMsg;
            string? minStr = null;
            string? maxStr = null;

            if (rule.Kind == ValidationRuleKindSpec.Length)
            {
               failCond = $"{lenVar} < {rule.IntArg1.ToString(CultureInfo.InvariantCulture)} || {lenVar} > {rule.IntArg2.ToString(CultureInfo.InvariantCulture)}";
               defCode = "validation.length";
               minStr = rule.IntArg1.ToString(CultureInfo.InvariantCulture);
               maxStr = rule.IntArg2.ToString(CultureInfo.InvariantCulture);
               defMsg = $"{member.DisplayName} length must be between {minStr} and {maxStr}.";
            }
            else if (rule.Kind == ValidationRuleKindSpec.MinLength)
            {
               failCond = $"{lenVar} < {rule.IntArg1.ToString(CultureInfo.InvariantCulture)}";
               defCode = "validation.min_length";
               minStr = rule.IntArg1.ToString(CultureInfo.InvariantCulture);
               defMsg = $"{member.DisplayName} must have a length of at least {minStr}.";
            }
            else if (rule.Kind == ValidationRuleKindSpec.MaxLength)
            {
               failCond = $"{lenVar} > {rule.IntArg1.ToString(CultureInfo.InvariantCulture)}";
               defCode = "validation.max_length";
               maxStr = rule.IntArg1.ToString(CultureInfo.InvariantCulture);
               defMsg = $"{member.DisplayName} must have a length of at most {maxStr}.";
            }
            else
            {
               failCond = $"{lenVar} != {rule.IntArg1.ToString(CultureInfo.InvariantCulture)}";
               defCode = "validation.exact_length";
               minStr = rule.IntArg1.ToString(CultureInfo.InvariantCulture);
               maxStr = minStr;
               defMsg = $"{member.DisplayName} must have an exact length of {minStr}.";
            }

            writer.WriteLineInterpolated($"if ({failCond})");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? defCode, rule.Message ?? defMsg, rule.Severity, rule.RuleSet, null, member.IsSensitive, min: minStr, max: maxStr);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.Range:
         {
            var targetType = member.TypeSafeIdUnderlyingTypeName ?? member.UnwrappedTypeName;
            var minExpr = BuildLiteralExpression(rule.Arg1!, targetType, member.ValueCategory);
            var maxExpr = BuildLiteralExpression(rule.Arg2!, targetType, member.ValueCategory);
            var lowValidOp = rule.BoolArg1 ? ">" : ">=";
            var highValidOp = rule.BoolArg2 ? "<" : "<=";
            writer.WriteLineInterpolated($"if (!({numExpr} {lowValidOp} {minExpr} && {numExpr} {highValidOp} {maxExpr}))");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? "validation.range",
               rule.Message ?? $"{member.DisplayName} must be between {rule.Arg1} and {rule.Arg2}.",
               rule.Severity,
               rule.RuleSet,
               BuildAttemptedExpr(valVar, member.IsSensitive),
               member.IsSensitive,
               min: rule.Arg1,
               max: rule.Arg2);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.Min:
         case ValidationRuleKindSpec.GreaterThan:
         {
            var targetType = member.TypeSafeIdUnderlyingTypeName ?? member.UnwrappedTypeName;
            var boundExpr = BuildLiteralExpression(rule.Arg1!, targetType, member.ValueCategory);
            var isExclusive = rule.Kind == ValidationRuleKindSpec.GreaterThan || rule.BoolArg1;
            var validOp = isExclusive ? ">" : ">=";
            var defCode = rule.Kind == ValidationRuleKindSpec.GreaterThan ? "validation.greater_than" : "validation.min";
            var defMsg = isExclusive
               ? $"{member.DisplayName} must be greater than {rule.Arg1}."
               : $"{member.DisplayName} must be at least {rule.Arg1}.";
            writer.WriteLineInterpolated($"if (!({numExpr} {validOp} {boundExpr}))");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? defCode, rule.Message ?? defMsg, rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive, min: rule.Arg1);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.Max:
         case ValidationRuleKindSpec.LessThan:
         {
            var targetType = member.TypeSafeIdUnderlyingTypeName ?? member.UnwrappedTypeName;
            var boundExpr = BuildLiteralExpression(rule.Arg1!, targetType, member.ValueCategory);
            var isExclusive = rule.Kind == ValidationRuleKindSpec.LessThan || rule.BoolArg1;
            var validOp = isExclusive ? "<" : "<=";
            var defCode = rule.Kind == ValidationRuleKindSpec.LessThan ? "validation.less_than" : "validation.max";
            var defMsg = isExclusive
               ? $"{member.DisplayName} must be less than {rule.Arg1}."
               : $"{member.DisplayName} must be at most {rule.Arg1}.";
            writer.WriteLineInterpolated($"if (!({numExpr} {validOp} {boundExpr}))");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? defCode, rule.Message ?? defMsg, rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive, max: rule.Arg1);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.Positive:
            EmitZeroSignCheck(ref writer, in member, in rule, numExpr, valVar, displayEsc, ">", "validation.positive", $"{member.DisplayName} must be greater than zero.");
            break;

         case ValidationRuleKindSpec.NonNegative:
            EmitZeroSignCheck(ref writer, in member, in rule, numExpr, valVar, displayEsc, ">=", "validation.non_negative", $"{member.DisplayName} cannot be negative.");
            break;

         case ValidationRuleKindSpec.Negative:
            EmitZeroSignCheck(ref writer, in member, in rule, numExpr, valVar, displayEsc, "<", "validation.negative", $"{member.DisplayName} must be negative.");
            break;

         case ValidationRuleKindSpec.NonPositive:
            EmitZeroSignCheck(ref writer, in member, in rule, numExpr, valVar, displayEsc, "<=", "validation.non_positive", $"{member.DisplayName} must be zero or negative.");
            break;

         case ValidationRuleKindSpec.Finite:
         {
            var finiteCall = member.ValueCategory switch
            {
               ValueCategorySpec.Float => $"!float.IsFinite({valVar})",
               ValueCategorySpec.Double => $"!double.IsFinite({valVar})",
               _ => $"!global::System.Half.IsFinite({valVar})"
            };
            writer.WriteLineInterpolated($"if ({finiteCall})");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.finite", rule.Message ?? $"{member.DisplayName} must be a finite number.", rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.PrecisionScale:
            writer.WriteLineInterpolated($"if (!global::Beskar.Validation.Helpers.ValidationFinancialHelpers.HasValidPrecisionScale({valVar}, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)}, {rule.IntArg2.ToString(CultureInfo.InvariantCulture)}, {(rule.BoolArg1 ? "true" : "false")}))");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.precision_scale", rule.Message ?? $"{member.DisplayName} exceeds precision {rule.IntArg1.ToString(CultureInfo.InvariantCulture)} and scale {rule.IntArg2.ToString(CultureInfo.InvariantCulture)}.", rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive, min: rule.IntArg1.ToString(CultureInfo.InvariantCulture), max: rule.IntArg2.ToString(CultureInfo.InvariantCulture));
            writer.CloseBody();
            break;

         case ValidationRuleKindSpec.MultipleOf:
         {
            var targetType = member.TypeSafeIdUnderlyingTypeName ?? member.UnwrappedTypeName;
            var stepExpr = BuildLiteralExpression(rule.Arg1!, targetType, member.ValueCategory);
            var call = member.ValueCategory is ValueCategorySpec.Float or ValueCategorySpec.Double or ValueCategorySpec.Half
               ? $"!global::Beskar.Validation.Helpers.ValidationFinancialHelpers.IsMultipleOf((double){numExpr}, (double){stepExpr})"
               : member.ValueCategory == ValueCategorySpec.Decimal
                  ? $"!global::Beskar.Validation.Helpers.ValidationFinancialHelpers.IsMultipleOf({numExpr}, {stepExpr})"
                  : $"({numExpr} % {stepExpr}) != 0";

            writer.WriteLineInterpolated($"if ({call})");
            writer.OpenBody();
            EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.multiple_of", rule.Message ?? $"{member.DisplayName} must be a multiple of {rule.Arg1}.", rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive, extra: rule.Arg1);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.Email:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationNetworkHelpers.IsValidEmail(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.email", $"{member.DisplayName} must be a valid email address.");
            break;

         case ValidationRuleKindSpec.Url:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationNetworkHelpers.IsValidUrl({valVar}, (global::Beskar.Validation.Contracts.Enums.UriConstraintKind){rule.IntArg1.ToString(CultureInfo.InvariantCulture)}, {(rule.BoolArg1 ? "true" : "false")}, {(rule.BoolArg2 ? "true" : "false")}, {(rule.BoolArg3 ? "true" : "false")})", "validation.url", $"{member.DisplayName} must be a valid URL.");
            break;

         case ValidationRuleKindSpec.IpAddress:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationNetworkHelpers.IsValidIpAddress(global::System.MemoryExtensions.AsSpan({valVar}), (global::Beskar.Validation.Contracts.Enums.IpAddressFamily){rule.IntArg1.ToString(CultureInfo.InvariantCulture)}, {(rule.BoolArg1 ? "true" : "false")}, {(rule.BoolArg2 ? "true" : "false")}, {(rule.BoolArg3 ? "true" : "false")})", "validation.ip_address", $"{member.DisplayName} must be a valid IP address.");
            break;

         case ValidationRuleKindSpec.Hostname:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationNetworkHelpers.IsValidHostname(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.hostname", $"{member.DisplayName} must be a valid hostname.");
            break;

         case ValidationRuleKindSpec.PhoneNumber:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationNetworkHelpers.IsValidPhoneNumber(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.phone_number", $"{member.DisplayName} must be a valid phone number.");
            break;

         case ValidationRuleKindSpec.CreditCard:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationFinancialHelpers.IsValidCreditCard(global::System.MemoryExtensions.AsSpan({valVar}), (global::Beskar.Validation.Contracts.Enums.CreditCardNetwork){rule.IntArg1.ToString(CultureInfo.InvariantCulture)}, {(rule.BoolArg1 ? "true" : "false")})", "validation.credit_card", $"{member.DisplayName} must be a valid payment card number.");
            break;

         case ValidationRuleKindSpec.Iban:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationFinancialHelpers.IsValidIban(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.iban", $"{member.DisplayName} must be a valid IBAN.");
            break;

         case ValidationRuleKindSpec.IsoCountryCode:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidIsoCountryCode(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.iso_country_code", $"{member.DisplayName} must be a valid ISO 3166-1 alpha-2 country code.");
            break;

         case ValidationRuleKindSpec.IsoCurrencyCode:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidIsoCurrencyCode(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.iso_currency_code", $"{member.DisplayName} must be a valid ISO 4217 currency code.");
            break;

         case ValidationRuleKindSpec.Bcp47Language:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidBcp47Language(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.bcp47_language", $"{member.DisplayName} must be a valid BCP-47 language tag.");
            break;

         case ValidationRuleKindSpec.GuidFormat:
         {
            var pred = member.ValueCategory == ValueCategorySpec.String
               ? $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidGuid(global::System.MemoryExtensions.AsSpan({valVar}), {rule.IntArg1.ToString(CultureInfo.InvariantCulture)}, {(rule.BoolArg1 ? "true" : "false")})"
               : $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidGuidValue({numExpr}, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)}, {(rule.BoolArg1 ? "true" : "false")})";
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, pred, "validation.guid", $"{member.DisplayName} must be a valid GUID.");
            break;
         }

         case ValidationRuleKindSpec.Base64:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidBase64(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.base64", $"{member.DisplayName} must be valid Base64.");
            break;

         case ValidationRuleKindSpec.Base64Url:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidBase64Url(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.base64_url", $"{member.DisplayName} must be valid URL-safe Base64.");
            break;

         case ValidationRuleKindSpec.Hex:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidHex(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")}, {(rule.BoolArg2 ? "true" : "false")})", "validation.hex", $"{member.DisplayName} must be valid hexadecimal.");
            break;

         case ValidationRuleKindSpec.JsonString:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidJson(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")}, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.json", $"{member.DisplayName} must be valid JSON.");
            break;

         case ValidationRuleKindSpec.Slug:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidSlug(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.slug", $"{member.DisplayName} must be a valid lowercase slug.");
            break;

         case ValidationRuleKindSpec.SemVer:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidSemVer(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.semver", $"{member.DisplayName} must be a valid Semantic Versioning 2.0.0 string.");
            break;

         case ValidationRuleKindSpec.Ascii:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsAscii(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.ascii", $"{member.DisplayName} must contain only ASCII characters.");
            break;

         case ValidationRuleKindSpec.Alpha:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsAlpha(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.alpha", $"{member.DisplayName} must contain only letters.");
            break;

         case ValidationRuleKindSpec.AlphaNumeric:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsAlphaNumeric(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")})", "validation.alphanumeric", $"{member.DisplayName} must contain only letters and digits.");
            break;

         case ValidationRuleKindSpec.DigitsOnly:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsDigitsOnly(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.digits_only", $"{member.DisplayName} must contain only digits.");
            break;

         case ValidationRuleKindSpec.NoWhitespace:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.HasNoWhitespace(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.no_whitespace", $"{member.DisplayName} cannot contain whitespace.");
            break;

         case ValidationRuleKindSpec.NoControlChars:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.HasNoControlChars(global::System.MemoryExtensions.AsSpan({valVar}), {(rule.BoolArg1 ? "true" : "false")}, {(rule.BoolArg2 ? "true" : "false")})", "validation.no_control_chars", $"{member.DisplayName} cannot contain control characters.");
            break;

         case ValidationRuleKindSpec.Trimmed:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.IsTrimmed(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.trimmed", $"{member.DisplayName} cannot have leading or trailing whitespace.");
            break;

         case ValidationRuleKindSpec.StartsWith:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::System.MemoryExtensions.StartsWith(global::System.MemoryExtensions.AsSpan({valVar}), global::System.MemoryExtensions.AsSpan(\"{ValidationGenerator.EscapeString(rule.Arg1 ?? string.Empty)}\"), (global::System.StringComparison){rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.starts_with", $"{member.DisplayName} must start with '{rule.Arg1}'.");
            break;

         case ValidationRuleKindSpec.EndsWith:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::System.MemoryExtensions.EndsWith(global::System.MemoryExtensions.AsSpan({valVar}), global::System.MemoryExtensions.AsSpan(\"{ValidationGenerator.EscapeString(rule.Arg1 ?? string.Empty)}\"), (global::System.StringComparison){rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.ends_with", $"{member.DisplayName} must end with '{rule.Arg1}'.");
            break;

         case ValidationRuleKindSpec.Contains:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::System.MemoryExtensions.Contains(global::System.MemoryExtensions.AsSpan({valVar}), global::System.MemoryExtensions.AsSpan(\"{ValidationGenerator.EscapeString(rule.Arg1 ?? string.Empty)}\"), (global::System.StringComparison){rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.contains", $"{member.DisplayName} must contain '{rule.Arg1}'.");
            break;

         case ValidationRuleKindSpec.DoesNotContain:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"!global::System.MemoryExtensions.Contains(global::System.MemoryExtensions.AsSpan({valVar}), global::System.MemoryExtensions.AsSpan(\"{ValidationGenerator.EscapeString(rule.Arg1 ?? string.Empty)}\"), (global::System.StringComparison){rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.does_not_contain", $"{member.DisplayName} cannot contain '{rule.Arg1}'.");
            break;

         case ValidationRuleKindSpec.Pattern:
         {
            var regexField = $"__beskarPattern{(_regexCounter++).ToString(CultureInfo.InvariantCulture)}";
            var timeoutVar = $"__reTimeout{memberIndex.ToString(CultureInfo.InvariantCulture)}_{ruleIndex.ToString(CultureInfo.InvariantCulture)}";
            writer.WriteLineInterpolated($"if (!global::Beskar.Validation.Helpers.ValidationRegexHelpers.SafeIsMatch({regexField}, global::System.MemoryExtensions.AsSpan({valVar}), out var {timeoutVar}))");
            writer.OpenBody();
            EmitAddError(
               ref writer,
               displayEsc,
               rule.Code ?? $"({timeoutVar} ? \"validation.pattern.timeout\" : \"validation.pattern\")",
               rule.Message ?? $"{member.DisplayName} does not match the required pattern.",
               rule.Severity,
               rule.RuleSet,
               BuildAttemptedExpr(valVar, member.IsSensitive),
               member.IsSensitive,
               codeIsRawExpression: rule.Code is null);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.AllowedValues:
         case ValidationRuleKindSpec.DisallowedValues:
            EmitValueSetRule(ref writer, in member, in rule, valVar, displayEsc);
            break;

         case ValidationRuleKindSpec.Parsable:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationStringHelpers.TrySpanParse<{rule.Arg1}>(global::System.MemoryExtensions.AsSpan({valVar}))", "validation.parsable", $"{member.DisplayName} must be parseable as {rule.Arg2 ?? rule.Arg1}.");
            break;

         case ValidationRuleKindSpec.DefinedEnum:
            EmitDefinedEnumCheck(ref writer, valVar, member.UnwrappedTypeName, member.ValueCategory, member.EnumMembers.Array, member.FlagsAllBitsMask, rule.BoolArg1, displayEsc, member.DisplayName, in rule, member.IsSensitive);
            break;

         case ValidationRuleKindSpec.ValidTypeSafeId:
            EmitValidTypeSafeIdCheck(ref writer, valVar, member.ValueCategory, member.TypeSafeIdUnderlyingTypeName, rule.BoolArg1, rule.IntArg1, displayEsc, member.DisplayName, in rule, member.IsSensitive);
            break;

         case ValidationRuleKindSpec.InPast:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, member.ValueCategory == ValueCategorySpec.DateOnly ? $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.IsInPast({valVar}, context.TimeProvider)" : $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.IsInPast({valVar}, context.TimeProvider, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.in_past", $"{member.DisplayName} must be in the past.");
            break;

         case ValidationRuleKindSpec.InFuture:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, member.ValueCategory == ValueCategorySpec.DateOnly ? $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.IsInFuture({valVar}, context.TimeProvider)" : $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.IsInFuture({valVar}, context.TimeProvider, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.in_future", $"{member.DisplayName} must be in the future.");
            break;

         case ValidationRuleKindSpec.WithinPast:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.IsWithinPast({valVar}, context.TimeProvider, {rule.LongArg1.ToString(CultureInfo.InvariantCulture)}L)", "validation.within_past", $"{member.DisplayName} must be within the last {rule.LongArg1.ToString(CultureInfo.InvariantCulture)} seconds.");
            break;

         case ValidationRuleKindSpec.WithinFuture:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.IsWithinFuture({valVar}, context.TimeProvider, {rule.LongArg1.ToString(CultureInfo.InvariantCulture)}L)", "validation.within_future", $"{member.DisplayName} must be within the next {rule.LongArg1.ToString(CultureInfo.InvariantCulture)} seconds.");
            break;

         case ValidationRuleKindSpec.MinAge:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.MeetsMinAge({valVar}, context.TimeProvider, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.min_age", $"{member.DisplayName} requires an age of at least {rule.IntArg1.ToString(CultureInfo.InvariantCulture)} years.", min: rule.IntArg1.ToString(CultureInfo.InvariantCulture));
            break;

         case ValidationRuleKindSpec.MaxAge:
            EmitSpanPredicateRule(ref writer, in member, in rule, valVar, displayEsc, $"global::Beskar.Validation.Helpers.ValidationTemporalHelpers.MeetsMaxAge({valVar}, context.TimeProvider, {rule.IntArg1.ToString(CultureInfo.InvariantCulture)})", "validation.max_age", $"{member.DisplayName} allows an age of at most {rule.IntArg1.ToString(CultureInfo.InvariantCulture)} years.", max: rule.IntArg1.ToString(CultureInfo.InvariantCulture));
            break;

         case ValidationRuleKindSpec.EqualToProperty:
         case ValidationRuleKindSpec.NotEqualToProperty:
         case ValidationRuleKindSpec.GreaterThanProperty:
         case ValidationRuleKindSpec.GreaterThanOrEqualToProperty:
         case ValidationRuleKindSpec.LessThanProperty:
         case ValidationRuleKindSpec.LessThanOrEqualToProperty:
            EmitPropertyComparisonRule(ref writer, in member, in rule, numExpr, valVar, displayEsc);
            break;

         case ValidationRuleKindSpec.ValidateNested:
            writer.WriteLineInterpolated($"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.ValidateNested(in {valVar}, ref context, \"{displayEsc}\");");
            break;

         case ValidationRuleKindSpec.ValidateEach:
            EmitValidateEachRule(ref writer, in member, in rule, valVar, displayEsc, memberIndex);
            break;

         case ValidationRuleKindSpec.UniqueItems:
            EmitUniqueItemsRule(ref writer, in member, in rule, valVar, displayEsc);
            break;

         case ValidationRuleKindSpec.ItemNotNull:
         case ValidationRuleKindSpec.ItemNotEmpty:
         case ValidationRuleKindSpec.ItemLength:
         case ValidationRuleKindSpec.ItemRange:
         case ValidationRuleKindSpec.ItemEmail:
         case ValidationRuleKindSpec.ItemDefinedEnum:
         case ValidationRuleKindSpec.ItemValidTypeSafeId:
            EmitPerItemScalarRule(ref writer, in member, in rule, valVar, displayEsc, memberIndex, ruleIndex);
            break;
      }

      CloseRuleGuards(ref writer, in rule);
      writer.CloseBody();
   }

   private void EmitZeroSignCheck(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string numExpr,
      string valVar,
      string displayEsc,
      string validOp,
      string defaultCode,
      string defaultMsg)
   {
      var zero = member.ValueCategory switch
      {
         ValueCategorySpec.Decimal => "0m",
         ValueCategorySpec.Float => "0f",
         ValueCategorySpec.Double => "0d",
         ValueCategorySpec.Half => "(global::System.Half)0",
         _ => "0"
      };

      writer.WriteLineInterpolated($"if (!({numExpr} {validOp} {zero}))");
      writer.OpenBody();
      EmitAddError(ref writer, displayEsc, rule.Code ?? defaultCode, rule.Message ?? defaultMsg, rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive);
      writer.CloseBody();
   }

   private void EmitDirectEqualityRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string rawVar,
      string displayEsc)
   {
      var otherRaw = $"instance.{ValidationGenerator.EscapeIdentifier(rule.TargetPropertyName!)}";
      var isEqualRule = rule.Kind == ValidationRuleKindSpec.EqualToProperty;
      var defCode = isEqualRule ? "validation.equal_to" : "validation.not_equal_to";
      var defMsg = isEqualRule
         ? $"{member.DisplayName} must equal {rule.TargetPropertyName}."
         : $"{member.DisplayName} must differ from {rule.TargetPropertyName}.";

      var targetIsWrapped = rule.TargetPropertyWrapper != WrapperKindSpec.None;

      if (targetIsWrapped)
      {
         writer.WriteLineInterpolated($"if (!{otherRaw}.IsOmitted)");
         writer.OpenBody();
      }

      string eqExpr;

      if (targetIsWrapped)
      {
         var leftIsNull = member.NullableKind is NullableKindSpec.NullableValue
            ? $"!{rawVar}.HasValue"
            : member.NullableKind is NullableKindSpec.NonNullableValue
               ? "false"
               : $"{rawVar} is null";

         var leftVal = member.NullableKind == NullableKindSpec.NullableValue ? $"{rawVar}.Value" : rawVar;
         var rightVal = rule.TargetPropertyNullable == NullableKindSpec.NullableValue ? $"{otherRaw}.Value.Value" : $"{otherRaw}.Value";
         var rightIsNull = rule.TargetPropertyNullable == NullableKindSpec.NullableValue
            ? $"({otherRaw}.IsNull || !{otherRaw}.Value.HasValue)"
            : rule.TargetPropertyNullable is NullableKindSpec.NonNullableValue
               ? $"{otherRaw}.IsNull"
               : $"({otherRaw}.IsNull || {otherRaw}.Value is null)";

         var valCmp = member.ValueCategory == ValueCategorySpec.String && rule.TargetPropertyCategory == ValueCategorySpec.String
            ? $"string.Equals({leftVal}, {rightVal}, {(rule.BoolArg1 ? "global::System.StringComparison.OrdinalIgnoreCase" : "global::System.StringComparison.Ordinal")})"
            : $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({leftVal}, {rightVal})";

         if (member.NullableKind == NullableKindSpec.NonNullableValue)
         {
            eqExpr = $"(!({rightIsNull}) && {valCmp})";
         }
         else
         {
            eqExpr = $"((({leftIsNull}) && ({rightIsNull})) || (!({leftIsNull}) && !({rightIsNull}) && {valCmp}))";
         }
      }
      else if (member.ValueCategory == ValueCategorySpec.String && rule.TargetPropertyCategory == ValueCategorySpec.String)
      {
         eqExpr = $"string.Equals({rawVar}, {otherRaw}, {(rule.BoolArg1 ? "global::System.StringComparison.OrdinalIgnoreCase" : "global::System.StringComparison.Ordinal")})";
      }
      else if (member.NullableKind == NullableKindSpec.NonNullableValue && rule.TargetPropertyNullable == NullableKindSpec.NullableValue)
      {
         eqExpr = $"({otherRaw}.HasValue && global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({rawVar}, {otherRaw}.Value))";
      }
      else if (member.NullableKind == NullableKindSpec.NullableValue && rule.TargetPropertyNullable == NullableKindSpec.NonNullableValue)
      {
         eqExpr = $"({rawVar}.HasValue && global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({rawVar}.Value, {otherRaw}))";
      }
      else if (member.NullableKind == NullableKindSpec.NullableValue && rule.TargetPropertyNullable == NullableKindSpec.NullableValue)
      {
         eqExpr = $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}?>.Default.Equals({rawVar}, {otherRaw})";
      }
      else if (member.NullableKind is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef)
      {
         eqExpr = $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({rawVar}!, {otherRaw}!)";
      }
      else
      {
         eqExpr = $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({rawVar}, {otherRaw})";
      }

      var failCond = isEqualRule ? $"!{eqExpr}" : eqExpr;
      writer.WriteLineInterpolated($"if ({failCond})");
      writer.OpenBody();
      EmitAddError(
         ref writer,
         displayEsc,
         rule.Code ?? defCode,
         rule.Message ?? defMsg,
         rule.Severity,
         rule.RuleSet,
         null,
         member.IsSensitive,
         target: rule.TargetPropertyName);
      writer.CloseBody();

      if (targetIsWrapped)
      {
         writer.CloseBody();
      }
   }

   private void EmitWrappedEqualityRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string rawVar,
      string displayEsc)
   {
      var otherRaw = $"instance.{ValidationGenerator.EscapeIdentifier(rule.TargetPropertyName!)}";
      var isEqualRule = rule.Kind == ValidationRuleKindSpec.EqualToProperty;
      var defCode = isEqualRule ? "validation.equal_to" : "validation.not_equal_to";
      var defMsg = isEqualRule
         ? $"{member.DisplayName} must equal {rule.TargetPropertyName}."
         : $"{member.DisplayName} must differ from {rule.TargetPropertyName}.";

      var targetIsWrapped = rule.TargetPropertyWrapper != WrapperKindSpec.None;

      if (targetIsWrapped)
      {
         writer.WriteLineInterpolated($"if (!{otherRaw}.IsOmitted)");
         writer.OpenBody();
      }

      var leftIsNull = member.NullableKind == NullableKindSpec.NullableValue
         ? $"({rawVar}.IsNull || !{rawVar}.Value.HasValue)"
         : member.NullableKind == NullableKindSpec.NonNullableValue
            ? $"{rawVar}.IsNull"
            : $"({rawVar}.IsNull || {rawVar}.Value is null)";

      var leftVal = member.NullableKind == NullableKindSpec.NullableValue ? $"{rawVar}.Value.Value" : $"{rawVar}.Value";

      string rightIsNull;
      string rightVal;

      if (targetIsWrapped)
      {
         rightIsNull = rule.TargetPropertyNullable == NullableKindSpec.NullableValue
            ? $"({otherRaw}.IsNull || !{otherRaw}.Value.HasValue)"
            : rule.TargetPropertyNullable == NullableKindSpec.NonNullableValue
               ? $"{otherRaw}.IsNull"
               : $"({otherRaw}.IsNull || {otherRaw}.Value is null)";
         rightVal = rule.TargetPropertyNullable == NullableKindSpec.NullableValue ? $"{otherRaw}.Value.Value" : $"{otherRaw}.Value";
      }
      else
      {
         rightIsNull = rule.TargetPropertyNullable == NullableKindSpec.NullableValue
            ? $"!{otherRaw}.HasValue"
            : rule.TargetPropertyNullable == NullableKindSpec.NonNullableValue
               ? "false"
               : $"{otherRaw} is null";
         rightVal = rule.TargetPropertyNullable == NullableKindSpec.NullableValue ? $"{otherRaw}.Value" : otherRaw;
      }

      var valCmp = member.ValueCategory == ValueCategorySpec.String && rule.TargetPropertyCategory == ValueCategorySpec.String
         ? $"string.Equals({leftVal}, {rightVal}, {(rule.BoolArg1 ? "global::System.StringComparison.OrdinalIgnoreCase" : "global::System.StringComparison.Ordinal")})"
         : $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({leftVal}, {rightVal})";

      var eqExpr = rightIsNull == "false"
         ? $"(!({leftIsNull}) && {valCmp})"
         : $"((({leftIsNull}) && ({rightIsNull})) || (!({leftIsNull}) && !({rightIsNull}) && {valCmp}))";

      var failCond = isEqualRule ? $"!{eqExpr}" : eqExpr;
      writer.WriteLineInterpolated($"if ({failCond})");
      writer.OpenBody();
      EmitAddError(
         ref writer,
         displayEsc,
         rule.Code ?? defCode,
         rule.Message ?? defMsg,
         rule.Severity,
         rule.RuleSet,
         null,
         member.IsSensitive,
         target: rule.TargetPropertyName);
      writer.CloseBody();

      if (targetIsWrapped)
      {
         writer.CloseBody();
      }
   }

   private void EmitSpanPredicateRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string valVar,
      string displayEsc,
      string validPredicateExpr,
      string defaultCode,
      string defaultMessage,
      string? min = null,
      string? max = null)
   {
      writer.WriteLineInterpolated($"if (!({validPredicateExpr}))");
      writer.OpenBody();
      EmitAddError(
         ref writer,
         displayEsc,
         rule.Code ?? defaultCode,
         rule.Message ?? defaultMessage,
         rule.Severity,
         rule.RuleSet,
         BuildAttemptedExpr(valVar, member.IsSensitive),
         member.IsSensitive,
         min: min,
         max: max);
      writer.CloseBody();
   }

   private void EmitValueSetRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string valVar,
      string displayEsc)
   {
      var vals = rule.Values.Array;
      var sb = new StringBuilder(vals.Length * 16);

      if (member.ValueCategory == ValueCategorySpec.String && rule.BoolArg1)
      {
         for (var i = 0; i < vals.Length; i++)
         {
            if (i > 0)
            {
               sb.Append(" || ");
            }

            sb.Append($"string.Equals({valVar}, {vals[i]}, global::System.StringComparison.OrdinalIgnoreCase)");
         }
      }
      else if (member.ValueCategory == ValueCategorySpec.Half)
      {
         for (var i = 0; i < vals.Length; i++)
         {
            if (i > 0)
            {
               sb.Append(" || ");
            }

            sb.Append($"({valVar} == {vals[i]})");
         }
      }
      else
      {
         sb.Append($"{valVar} is ");

         for (var i = 0; i < vals.Length; i++)
         {
            if (i > 0)
            {
               sb.Append(" or ");
            }

            sb.Append(vals[i]);
         }
      }

      var isAllowed = rule.Kind == ValidationRuleKindSpec.AllowedValues;
      var failCond = isAllowed ? $"!({sb})" : $"({sb})";
      var defCode = isAllowed ? "validation.allowed_values" : "validation.disallowed_values";
      var defMsg = isAllowed
         ? $"{member.DisplayName} is not an allowed value."
         : $"{member.DisplayName} contains a disallowed value.";

      writer.WriteLineInterpolated($"if ({failCond})");
      writer.OpenBody();
      EmitAddError(ref writer, displayEsc, rule.Code ?? defCode, rule.Message ?? defMsg, rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive);
      writer.CloseBody();
   }

   private void EmitDefinedEnumCheck(
      ref CodeTextWriter writer,
      string valVar,
      string enumTypeName,
      ValueCategorySpec category,
      EnumMemberInfoSpec[] enumMembers,
      ulong flagsMask,
      bool disallowZero,
      string displayEsc,
      string messageSubject,
      in ValidationRuleSpec rule,
      bool isSensitive)
   {
      string isValidExpr;

      if (category == ValueCategorySpec.FastEnum)
      {
         isValidExpr = $"{valVar}.IsFastDefined()";
      }
      else if (category == ValueCategorySpec.FlagsEnum)
      {
         isValidExpr = $"((unchecked((ulong){valVar}) & ~{flagsMask.ToString(CultureInfo.InvariantCulture)}UL) == 0UL)";
      }
      else if (enumMembers.Length == 0)
      {
         isValidExpr = "false";
      }
      else
      {
         var sb = new StringBuilder(enumMembers.Length * 24);
         sb.Append($"{valVar} is ");

         for (var i = 0; i < enumMembers.Length; i++)
         {
            if (i > 0)
            {
               sb.Append(" or ");
            }

            sb.Append($"{enumTypeName}.{ValidationGenerator.EscapeIdentifier(enumMembers[i].Name)}");
         }

         isValidExpr = $"({sb})";
      }

      if (disallowZero)
      {
         isValidExpr = $"(unchecked((ulong){valVar}) != 0UL && {isValidExpr})";
      }

      writer.WriteLineInterpolated($"if (!({isValidExpr}))");
      writer.OpenBody();
      EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.enum.undefined", rule.Message ?? $"{messageSubject} must be a valid defined enum value.", rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, isSensitive), isSensitive);
      writer.CloseBody();
   }

   private void EmitValidTypeSafeIdCheck(
      ref CodeTextWriter writer,
      string valVar,
      ValueCategorySpec category,
      string? underlyingTypeName,
      bool requirePositive,
      int guidVersion,
      string displayEsc,
      string messageSubject,
      in ValidationRuleSpec rule,
      bool isSensitive)
   {
      string invalidCond;

      if (category == ValueCategorySpec.TypeSafeIdGuid)
      {
         invalidCond = guidVersion is >= 1 and <= 8
            ? $"!global::Beskar.Validation.Helpers.ValidationStringHelpers.IsValidGuidValue({valVar}.Value, {guidVersion.ToString(CultureInfo.InvariantCulture)}, true)"
            : $"{valVar}.Value == global::System.Guid.Empty";
      }
      else if (category == ValueCategorySpec.TypeSafeIdSigned)
      {
         invalidCond = requirePositive ? $"{valVar}.Value <= 0" : $"{valVar}.Value == 0";
      }
      else if (category == ValueCategorySpec.TypeSafeIdUnsigned)
      {
         invalidCond = $"{valVar}.Value == 0";
      }
      else
      {
         var comparerType = underlyingTypeName ?? "object";
         invalidCond = $"global::System.Collections.Generic.EqualityComparer<{comparerType}>.Default.Equals({valVar}.Value, default)";
      }

      writer.WriteLineInterpolated($"if ({invalidCond})");
      writer.OpenBody();
      EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.id.empty", rule.Message ?? $"{messageSubject} must be a valid non-empty identifier.", rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, isSensitive), isSensitive);
      writer.CloseBody();
   }

   private void EmitPropertyComparisonRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string numExpr,
      string valVar,
      string displayEsc)
   {
      var otherRaw = $"instance.{ValidationGenerator.EscapeIdentifier(rule.TargetPropertyName!)}";
      var hasOtherGuard = rule.TargetPropertyWrapper != WrapperKindSpec.None
         || rule.TargetPropertyNullable is NullableKindSpec.NullableValue or NullableKindSpec.NullableRef or NullableKindSpec.ObliviousRef;

      if (hasOtherGuard)
      {
         var guard = rule.TargetPropertyWrapper != WrapperKindSpec.None
            ? (rule.TargetPropertyNullable == NullableKindSpec.NullableValue
               ? $"{otherRaw}.HasValue && {otherRaw}.Value.HasValue"
               : rule.TargetPropertyNullable is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef
                  ? $"{otherRaw}.HasValue && {otherRaw}.Value is not null"
                  : $"{otherRaw}.HasValue")
            : rule.TargetPropertyNullable == NullableKindSpec.NullableValue
               ? $"{otherRaw}.HasValue"
               : $"{otherRaw} is not null";

         writer.WriteLineInterpolated($"if ({guard})");
         writer.OpenBody();
      }

      var otherVal = rule.TargetPropertyWrapper != WrapperKindSpec.None
         ? (rule.TargetPropertyNullable == NullableKindSpec.NullableValue ? $"{otherRaw}.Value.Value" : $"{otherRaw}.Value")
         : rule.TargetPropertyNullable == NullableKindSpec.NullableValue
            ? $"{otherRaw}.Value"
            : otherRaw;

      var otherNumVal = ValidationGenerator.IsTypeSafeIdCategory(rule.TargetPropertyCategory)
         ? $"{otherVal}.Value"
         : otherVal;

      string failCond;
      string defCode;
      string defMsg;

      switch (rule.Kind)
      {
         case ValidationRuleKindSpec.EqualToProperty:
            failCond = member.ValueCategory == ValueCategorySpec.String && rule.TargetPropertyCategory == ValueCategorySpec.String
               ? $"!string.Equals({valVar}, {otherVal}, {(rule.BoolArg1 ? "global::System.StringComparison.OrdinalIgnoreCase" : "global::System.StringComparison.Ordinal")})"
               : $"!global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({valVar}, {otherVal})";
            defCode = "validation.equal_to";
            defMsg = $"{member.DisplayName} must equal {rule.TargetPropertyName}.";
            break;

         case ValidationRuleKindSpec.NotEqualToProperty:
            failCond = member.ValueCategory == ValueCategorySpec.String && rule.TargetPropertyCategory == ValueCategorySpec.String
               ? $"string.Equals({valVar}, {otherVal}, {(rule.BoolArg1 ? "global::System.StringComparison.OrdinalIgnoreCase" : "global::System.StringComparison.Ordinal")})"
               : $"global::System.Collections.Generic.EqualityComparer<{member.UnwrappedTypeName}>.Default.Equals({valVar}, {otherVal})";
            defCode = "validation.not_equal_to";
            defMsg = $"{member.DisplayName} must differ from {rule.TargetPropertyName}.";
            break;

         case ValidationRuleKindSpec.GreaterThanProperty:
            failCond = $"!({numExpr} > {otherNumVal})";
            defCode = "validation.greater_than_property";
            defMsg = $"{member.DisplayName} must be greater than {rule.TargetPropertyName}.";
            break;

         case ValidationRuleKindSpec.GreaterThanOrEqualToProperty:
            failCond = $"!({numExpr} >= {otherNumVal})";
            defCode = "validation.greater_than_or_equal_property";
            defMsg = $"{member.DisplayName} must be greater than or equal to {rule.TargetPropertyName}.";
            break;

         case ValidationRuleKindSpec.LessThanProperty:
            failCond = $"!({numExpr} < {otherNumVal})";
            defCode = "validation.less_than_property";
            defMsg = $"{member.DisplayName} must be less than {rule.TargetPropertyName}.";
            break;

         default:
            failCond = $"!({numExpr} <= {otherNumVal})";
            defCode = "validation.less_than_or_equal_property";
            defMsg = $"{member.DisplayName} must be less than or equal to {rule.TargetPropertyName}.";
            break;
      }

      writer.WriteLineInterpolated($"if ({failCond})");
      writer.OpenBody();
      EmitAddError(ref writer, displayEsc, rule.Code ?? defCode, rule.Message ?? defMsg, rule.Severity, rule.RuleSet, BuildAttemptedExpr(valVar, member.IsSensitive), member.IsSensitive, target: rule.TargetPropertyName);
      writer.CloseBody();

      if (hasOtherGuard)
      {
         writer.CloseBody();
      }
   }

   private void EmitValidateEachRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string valVar,
      string displayEsc,
      int memberIndex)
   {
      var disallowNull = rule.BoolArg1;
      writer.WriteLineInterpolated($"context.PushProperty(\"{displayEsc}\");");
      writer.WriteLine("try");
      writer.OpenBody();

      if (member.ValueCategory == ValueCategorySpec.Dictionary)
      {
         writer.WriteLineInterpolated($"foreach (var __kvp in {valVar})");
         writer.OpenBody();
         writer.WriteLine("if (context.ShouldStop)");
         writer.OpenBody();
         writer.WriteLine("break;");
         writer.CloseBody();
         writer.WriteLine("var __keyStr = global::System.Convert.ToString(__kvp.Key, global::System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;");
         writer.WriteLine("var __item = __kvp.Value;");

         if (disallowNull && member.CollectionElementNullableKind is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef or NullableKindSpec.NullableValue)
         {
            writer.WriteLine("if (__item is null)");
            writer.OpenBody();
            writer.WriteLine("context.PushKey(__keyStr);");
            EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.not_null", rule.Message ?? $"{member.DisplayName} cannot contain null entries.", rule.Severity, rule.RuleSet, "\"null\"", member.IsSensitive);
            writer.WriteLine("context.PopSegment();");
            writer.WriteLine("continue;");
            writer.CloseBody();
         }

         if (member.CollectionElementIsValidatable)
         {
            writer.WriteLineInterpolated($"if (__item is not null)");
            writer.OpenBody();
            var itemPass = member.CollectionElementNullableKind == NullableKindSpec.NullableValue ? "var __unwrappedItem = __item.Value;" : "var __unwrappedItem = __item;";
            writer.WriteLine(itemPass);
            writer.WriteLineInterpolated($"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.ValidateNestedDictionaryValue(in __unwrappedItem, ref context, \"{displayEsc}\", __keyStr);");
            writer.CloseBody();
         }

         writer.CloseBody();
      }
      else
      {
         var useIndexedFor = member.ValueCategory is ValueCategorySpec.Array or ValueCategorySpec.List or ValueCategorySpec.ReadOnlyList or ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory;
         var idxVar = $"__idx{memberIndex.ToString(CultureInfo.InvariantCulture)}";

         if (useIndexedFor)
         {
            var spanSetup = member.ValueCategory is ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory
               ? $"var __span{memberIndex.ToString(CultureInfo.InvariantCulture)} = {valVar}.Span;"
               : null;

            if (spanSetup is not null)
            {
               writer.WriteLine(spanSetup);
            }

            var target = spanSetup is not null ? $"__span{memberIndex.ToString(CultureInfo.InvariantCulture)}" : valVar;
            var countProp = member.ValueCategory is ValueCategorySpec.Array or ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory ? "Length" : "Count";

            writer.WriteLineInterpolated($"for (var {idxVar} = 0; {idxVar} < {target}.{countProp}; {idxVar}++)");
            writer.OpenBody();
            writer.WriteLine("if (context.ShouldStop)");
            writer.OpenBody();
            writer.WriteLine("break;");
            writer.CloseBody();
            writer.WriteLineInterpolated($"var __item = {target}[{idxVar}];");
         }
         else
         {
            writer.WriteLineInterpolated($"var {idxVar} = 0;");
            writer.WriteLineInterpolated($"foreach (var __item in {valVar})");
            writer.OpenBody();
            writer.WriteLine("if (context.ShouldStop)");
            writer.OpenBody();
            writer.WriteLine("break;");
            writer.CloseBody();
         }

         if (disallowNull && member.CollectionElementNullableKind is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef or NullableKindSpec.NullableValue)
         {
            writer.WriteLine("if (__item is null)");
            writer.OpenBody();
            writer.WriteLineInterpolated($"context.PushIndex({idxVar});");
            EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.not_null", rule.Message ?? $"{member.DisplayName} cannot contain null items.", rule.Severity, rule.RuleSet, "\"null\"", member.IsSensitive);
            writer.WriteLine("context.PopSegment();");

            if (!useIndexedFor)
            {
               writer.WriteLineInterpolated($"{idxVar}++;");
            }

            writer.WriteLine("continue;");
            writer.CloseBody();
         }

         if (member.CollectionElementIsValidatable)
         {
            if (member.CollectionElementNullableKind == NullableKindSpec.NullableValue)
            {
               writer.WriteLine("if (__item.HasValue)");
               writer.OpenBody();
               writer.WriteLine("var __unwrappedItem = __item.Value;");
               writer.WriteLineInterpolated($"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.ValidateNestedElement(in __unwrappedItem, ref context, \"{displayEsc}\", {idxVar});");
               writer.CloseBody();
            }
            else
            {
               writer.WriteLine("if (__item is not null)");
               writer.OpenBody();
               writer.WriteLine("var __unwrappedItem = __item;");
               writer.WriteLineInterpolated($"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.ValidateNestedElement(in __unwrappedItem, ref context, \"{displayEsc}\", {idxVar});");
               writer.CloseBody();
            }
         }

         if (!useIndexedFor)
         {
            writer.WriteLineInterpolated($"{idxVar}++;");
         }

         writer.CloseBody();
      }

      writer.CloseBody();
      writer.WriteLine("finally");
      writer.OpenBody();
      writer.WriteLine("context.PopSegment();");
      writer.CloseBody();
   }

   private void EmitUniqueItemsRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string valVar,
      string displayEsc)
   {
      var comparer = rule.BoolArg1 && rule.BoolArg2
         ? "global::System.StringComparer.OrdinalIgnoreCase"
         : "null";

      string checkExpr;

      if (!string.IsNullOrEmpty(rule.Arg1))
      {
         var sourceExpr = member.ValueCategory is ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory
            ? $"{valVar}.Span"
            : member.ValueCategory == ValueCategorySpec.Array
               ? $"global::System.MemoryExtensions.AsSpan({valVar})"
               : valVar;

         var keyPropIdent = ValidationGenerator.EscapeIdentifier(rule.Arg1!);
         var keyAccess = member.CollectionElementNullableKind switch
         {
            NullableKindSpec.NullableValue => $"static __k => __k!.Value.{keyPropIdent}",
            NullableKindSpec.NullableRef or NullableKindSpec.ObliviousRef => $"static __k => __k!.{keyPropIdent}",
            _ => $"static __k => __k.{keyPropIdent}"
         };

         checkExpr = $"global::Beskar.Validation.Helpers.ValidationCollectionHelpers.AreKeysUnique({sourceExpr}, {keyAccess}, {comparer})";
      }
      else if (member.ValueCategory == ValueCategorySpec.Array)
      {
         checkExpr = $"global::Beskar.Validation.Helpers.ValidationCollectionHelpers.AreItemsUnique(global::System.MemoryExtensions.AsSpan({valVar}), {comparer})";
      }
      else if (member.ValueCategory is ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory)
      {
         checkExpr = $"global::Beskar.Validation.Helpers.ValidationCollectionHelpers.AreItemsUnique({valVar}.Span, {comparer})";
      }
      else
      {
         checkExpr = $"global::Beskar.Validation.Helpers.ValidationCollectionHelpers.AreItemsUnique({valVar}, {comparer})";
      }

      writer.WriteLineInterpolated($"if (!{checkExpr})");
      writer.OpenBody();
      EmitAddError(ref writer, displayEsc, rule.Code ?? "validation.unique_items", rule.Message ?? $"{member.DisplayName} must contain unique items.", rule.Severity, rule.RuleSet, null, member.IsSensitive);
      writer.CloseBody();
   }

   private void EmitPerItemScalarRule(
      ref CodeTextWriter writer,
      in ValidatedMemberSpec member,
      in ValidationRuleSpec rule,
      string valVar,
      string displayEsc,
      int memberIndex,
      int ruleIndex)
   {
      var isDict = member.ValueCategory == ValueCategorySpec.Dictionary;
      var idxVar = $"__i{memberIndex.ToString(CultureInfo.InvariantCulture)}_{ruleIndex.ToString(CultureInfo.InvariantCulture)}";
      var useIndexedFor = !isDict && member.ValueCategory is ValueCategorySpec.Array or ValueCategorySpec.List or ValueCategorySpec.ReadOnlyList or ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory;

      writer.WriteLineInterpolated($"context.PushProperty(\"{displayEsc}\");");
      writer.WriteLine("try");
      writer.OpenBody();

      if (isDict)
      {
         writer.WriteLineInterpolated($"foreach (var __kvp in {valVar})");
         writer.OpenBody();
         writer.WriteLine("if (context.ShouldStop)");
         writer.OpenBody();
         writer.WriteLine("break;");
         writer.CloseBody();
         writer.WriteLine("var __keyStr = global::System.Convert.ToString(__kvp.Key, global::System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;");
         writer.WriteLine("var __el = __kvp.Value;");
         writer.WriteLine("context.PushKey(__keyStr);");
      }
      else if (useIndexedFor)
      {
         var isMem = member.ValueCategory is ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory;
         var target = isMem ? $"__mSpan{memberIndex.ToString(CultureInfo.InvariantCulture)}_{ruleIndex.ToString(CultureInfo.InvariantCulture)}" : valVar;

         if (isMem)
         {
            writer.WriteLineInterpolated($"var {target} = {valVar}.Span;");
         }

         var countProp = member.ValueCategory is ValueCategorySpec.Array or ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory ? "Length" : "Count";
         writer.WriteLineInterpolated($"for (var {idxVar} = 0; {idxVar} < {target}.{countProp}; {idxVar}++)");
         writer.OpenBody();
         writer.WriteLine("if (context.ShouldStop)");
         writer.OpenBody();
         writer.WriteLine("break;");
         writer.CloseBody();
         writer.WriteLineInterpolated($"var __el = {target}[{idxVar}];");
         writer.WriteLineInterpolated($"context.PushIndex({idxVar});");
      }
      else
      {
         writer.WriteLineInterpolated($"var {idxVar} = 0;");
         writer.WriteLineInterpolated($"foreach (var __el in {valVar})");
         writer.OpenBody();
         writer.WriteLine("if (context.ShouldStop)");
         writer.OpenBody();
         writer.WriteLine("break;");
         writer.CloseBody();
         writer.WriteLineInterpolated($"context.PushIndex({idxVar});");
      }

      writer.WriteLine("try");
      writer.OpenBody();

      switch (rule.Kind)
      {
         case ValidationRuleKindSpec.ItemNotNull:
            if (member.CollectionElementNullableKind is not NullableKindSpec.NonNullableValue)
            {
               writer.WriteLine("if (__el is null)");
               writer.OpenBody();
               EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.not_null", rule.Message ?? $"{member.DisplayName} item cannot be null.", rule.Severity, rule.RuleSet, "\"null\"", member.IsSensitive);
               writer.CloseBody();
            }

            break;

         case ValidationRuleKindSpec.ItemNotEmpty:
         {
            var populated = BuildPopulatedExpression("__el", WrapperKindSpec.None, member.CollectionElementNullableKind, member.CollectionElementCategory, rule.BoolArg1, member.CollectionElementTypeSafeIdUnderlyingTypeName);
            writer.WriteLineInterpolated($"if (!({populated}))");
            writer.OpenBody();
            EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.not_empty", rule.Message ?? $"{member.DisplayName} item cannot be empty.", rule.Severity, rule.RuleSet, null, member.IsSensitive);
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.ItemLength:
         {
            writer.WriteLine("if (__el is not null)");
            writer.OpenBody();
            var lenExpr = BuildLengthExpression("__el", ValueCategorySpec.String, (byte)rule.LongArg1);
            writer.WriteLineInterpolated($"var __elLen = {lenExpr};");
            writer.WriteLineInterpolated($"if (__elLen < {rule.IntArg1.ToString(CultureInfo.InvariantCulture)} || __elLen > {rule.IntArg2.ToString(CultureInfo.InvariantCulture)})");
            writer.OpenBody();
            EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.length", rule.Message ?? $"{member.DisplayName} item length must be between {rule.IntArg1.ToString(CultureInfo.InvariantCulture)} and {rule.IntArg2.ToString(CultureInfo.InvariantCulture)}.", rule.Severity, rule.RuleSet, null, member.IsSensitive, min: rule.IntArg1.ToString(CultureInfo.InvariantCulture), max: rule.IntArg2.ToString(CultureInfo.InvariantCulture));
            writer.CloseBody();
            writer.CloseBody();
            break;
         }

         case ValidationRuleKindSpec.ItemRange:
         {
            var isNullableVal = member.CollectionElementNullableKind == NullableKindSpec.NullableValue;

            if (isNullableVal)
            {
               writer.WriteLine("if (__el.HasValue)");
               writer.OpenBody();
            }

            var elRef = isNullableVal ? "__el.Value" : "__el";
            var numRef = ValidationGenerator.IsTypeSafeIdCategory(member.CollectionElementCategory) ? $"{elRef}.Value" : elRef;
            var targetType = member.CollectionElementTypeSafeIdUnderlyingTypeName ?? member.CollectionElementTypeName!;
            var minExpr = BuildLiteralExpression(rule.Arg1!, targetType, member.CollectionElementCategory);
            var maxExpr = BuildLiteralExpression(rule.Arg2!, targetType, member.CollectionElementCategory);

            writer.WriteLineInterpolated($"if (!({numRef} >= {minExpr} && {numRef} <= {maxExpr}))");
            writer.OpenBody();
            EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.range", rule.Message ?? $"{member.DisplayName} item must be between {rule.Arg1} and {rule.Arg2}.", rule.Severity, rule.RuleSet, BuildAttemptedExpr(elRef, member.IsSensitive), member.IsSensitive, min: rule.Arg1, max: rule.Arg2);
            writer.CloseBody();

            if (isNullableVal)
            {
               writer.CloseBody();
            }

            break;
         }

         case ValidationRuleKindSpec.ItemEmail:
            writer.WriteLine("if (__el is not null)");
            writer.OpenBody();
            writer.WriteLineInterpolated($"if (!global::Beskar.Validation.Helpers.ValidationNetworkHelpers.IsValidEmail(global::System.MemoryExtensions.AsSpan(__el), {(rule.BoolArg1 ? "true" : "false")}))");
            writer.OpenBody();
            EmitAddError(ref writer, string.Empty, rule.Code ?? "validation.email", rule.Message ?? $"{member.DisplayName} item must be a valid email address.", rule.Severity, rule.RuleSet, BuildAttemptedExpr("__el", member.IsSensitive), member.IsSensitive);
            writer.CloseBody();
            writer.CloseBody();
            break;

         case ValidationRuleKindSpec.ItemDefinedEnum:
         {
            var isNullableVal = member.CollectionElementNullableKind == NullableKindSpec.NullableValue;

            if (isNullableVal)
            {
               writer.WriteLine("if (__el.HasValue)");
               writer.OpenBody();
            }

            var elRef = isNullableVal ? "__el.Value" : "__el";
            EmitDefinedEnumCheck(ref writer, elRef, member.CollectionElementTypeName!, member.CollectionElementCategory, member.CollectionElementEnumMembers.Array, member.CollectionElementFlagsMask, rule.BoolArg1, string.Empty, $"{member.DisplayName} item", in rule, member.IsSensitive);

            if (isNullableVal)
            {
               writer.CloseBody();
            }

            break;
         }

         case ValidationRuleKindSpec.ItemValidTypeSafeId:
         {
            var isNullableVal = member.CollectionElementNullableKind == NullableKindSpec.NullableValue;

            if (isNullableVal)
            {
               writer.WriteLine("if (__el.HasValue)");
               writer.OpenBody();
            }

            var elRef = isNullableVal ? "__el.Value" : "__el";
            EmitValidTypeSafeIdCheck(ref writer, elRef, member.CollectionElementCategory, member.CollectionElementTypeSafeIdUnderlyingTypeName, rule.BoolArg1, rule.IntArg1, string.Empty, $"{member.DisplayName} item", in rule, member.IsSensitive);

            if (isNullableVal)
            {
               writer.CloseBody();
            }

            break;
         }
      }

      writer.CloseBody();
      writer.WriteLine("finally");
      writer.OpenBody();
      writer.WriteLine("context.PopSegment();");
      writer.CloseBody();

      if (!isDict && !useIndexedFor)
      {
         writer.WriteLineInterpolated($"{idxVar}++;");
      }

      writer.CloseBody();

      writer.CloseBody();
      writer.WriteLine("finally");
      writer.OpenBody();
      writer.WriteLine("context.PopSegment();");
      writer.CloseBody();
   }

   private void EmitCrossFieldGroup(ref CodeTextWriter writer, in CrossFieldGroupSpec group, int groupIndex)
   {
      writer.WriteLine("if (!context.ShouldStop)");
      writer.OpenBody();
      OpenRuleGuards(ref writer, group.RuleSet, group.WhenCondition, group.UnlessCondition);

      var countVar = $"__groupPopulated{groupIndex.ToString(CultureInfo.InvariantCulture)}";
      writer.WriteLineInterpolated($"var {countVar} = 0;");

      var members = group.Members.Array;
      var namesJoined = string.Join(", ", Array.ConvertAll(members, static m => m.DisplayName));

      for (var i = 0; i < members.Length; i++)
      {
         ref readonly var m = ref members[i];
         var pop = BuildPopulatedExpression($"instance.{ValidationGenerator.EscapeIdentifier(m.MemberName)}", m.WrapperKind, m.NullableKind, m.ValueCategory, false);
         writer.WriteLineInterpolated($"if ({pop}) {{ {countVar}++; }}");
      }

      string failCond;
      string defCode;
      string defMsg;

      if (group.Kind == CrossFieldGroupKindSpec.MutuallyExclusive)
      {
         failCond = $"{countVar} > 1";
         defCode = "validation.mutually_exclusive";
         defMsg = $"Only one of [{namesJoined}] may be provided.";
      }
      else if (group.Kind == CrossFieldGroupKindSpec.AtLeastOneRequired)
      {
         failCond = $"{countVar} == 0";
         defCode = "validation.at_least_one_required";
         defMsg = $"At least one of [{namesJoined}] must be provided.";
      }
      else
      {
         failCond = $"{countVar} > 0 && {countVar} < {members.Length.ToString(CultureInfo.InvariantCulture)}";
         defCode = "validation.all_or_none";
         defMsg = $"Either all or none of [{namesJoined}] must be provided.";
      }

      writer.WriteLineInterpolated($"if ({failCond})");
      writer.OpenBody();
      EmitAddError(ref writer, string.Empty, group.Code ?? defCode, group.Message ?? defMsg, group.Severity, group.RuleSet, null, false);
      writer.CloseBody();

      CloseRuleGuards(ref writer, group.RuleSet, group.WhenCondition, group.UnlessCondition);
      writer.CloseBody();
      writer.WriteLine();
   }

   private void EmitCustomRuleMethod(ref CodeTextWriter writer, in CustomRuleMethodSpec custom, string? valueVar, bool isMemberRule)
   {
      writer.WriteLine(isMemberRule ? "if (!context.ShouldStopMember)" : "if (!context.ShouldStop)");
      writer.OpenBody();
      OpenRuleGuards(ref writer, custom.RuleSet, custom.WhenCondition, custom.UnlessCondition);

      var receiver = custom.IsStatic ? ValidationGenerator.EscapeIdentifier(Spec.TypeName) + Spec.TypeParameters : "instance";
      var escapedMethod = ValidationGenerator.EscapeIdentifier(custom.MethodName);

      if (custom.Kind == CustomMethodKindSpec.ContextVoid)
      {
         writer.WriteLineInterpolated($"{receiver}.{escapedMethod}(ref context);");
      }
      else if (custom.Kind == CustomMethodKindSpec.BoolParameterless)
      {
         writer.WriteLineInterpolated($"if (!{receiver}.{escapedMethod}())");
         writer.OpenBody();
         EmitAddError(
            ref writer,
            ValidationGenerator.EscapeString(custom.DisplayName),
            custom.Code ?? "validation.custom",
            custom.Message ?? (string.IsNullOrEmpty(custom.DisplayName) ? "Custom validation failed." : $"{custom.DisplayName} failed custom validation."),
            custom.Severity,
            custom.RuleSet,
            null,
            false);
         writer.CloseBody();
      }
      else
      {
         writer.WriteLineInterpolated($"if (!{receiver}.{escapedMethod}({valueVar}))");
         writer.OpenBody();
         EmitAddError(
            ref writer,
            ValidationGenerator.EscapeString(custom.DisplayName),
            custom.Code ?? "validation.custom",
            custom.Message ?? $"{custom.DisplayName} failed custom validation.",
            custom.Severity,
            custom.RuleSet,
            null,
            false);
         writer.CloseBody();
      }

      CloseRuleGuards(ref writer, custom.RuleSet, custom.WhenCondition, custom.UnlessCondition);
      writer.CloseBody();
   }

   private void OpenRuleGuards(ref CodeTextWriter writer, in ValidationRuleSpec rule)
      => OpenRuleGuards(ref writer, rule.RuleSet, rule.WhenCondition, rule.UnlessCondition);

   private void OpenRuleGuards(
      ref CodeTextWriter writer,
      string? ruleSet,
      ConditionMemberSpec whenCond,
      ConditionMemberSpec unlessCond)
   {
      var parts = new List<string>(3);

      if (!string.IsNullOrEmpty(ruleSet))
      {
         parts.Add($"context.MatchesRuleSet(\"{ValidationGenerator.EscapeString(ruleSet!)}\")");
      }

      if (whenCond.HasValue)
      {
         parts.Add(BuildConditionInvocation(whenCond));
      }

      if (unlessCond.HasValue)
      {
         parts.Add($"!{BuildConditionInvocation(unlessCond)}");
      }

      if (parts.Count > 0)
      {
         writer.WriteLineInterpolated($"if ({string.Join(" && ", parts)})");
         writer.OpenBody();
      }
   }

   private void CloseRuleGuards(ref CodeTextWriter writer, in ValidationRuleSpec rule)
      => CloseRuleGuards(ref writer, rule.RuleSet, rule.WhenCondition, rule.UnlessCondition);

   private static void CloseRuleGuards(
      ref CodeTextWriter writer,
      string? ruleSet,
      ConditionMemberSpec whenCond,
      ConditionMemberSpec unlessCond)
   {
      if (!string.IsNullOrEmpty(ruleSet) || whenCond.HasValue || unlessCond.HasValue)
      {
         writer.CloseBody();
      }
   }

   private string BuildConditionInvocation(ConditionMemberSpec cond)
   {
      var receiver = cond.IsStatic ? ValidationGenerator.EscapeIdentifier(Spec.TypeName) + Spec.TypeParameters : "instance";
      var escapedName = ValidationGenerator.EscapeIdentifier(cond.Name);
      return cond.IsMethod ? $"{receiver}.{escapedName}()" : $"{receiver}.{escapedName}";
   }

   private static string BuildPropertyConditionExpression(in ValidationRuleSpec rule)
   {
      var raw = $"instance.{ValidationGenerator.EscapeIdentifier(rule.TargetPropertyName!)}";

      if (rule.TargetPropertyWrapper != WrapperKindSpec.None)
      {
         if (rule.BoolArg2)
         {
            return $"{raw}.IsNull";
         }

         return rule.TargetPropertyNullable == NullableKindSpec.NullableValue
            ? $"{raw}.HasValue && {raw}.Value.HasValue && ({raw}.Value.Value == {rule.Arg1})"
            : $"{raw}.HasValue && ({raw}.Value == {rule.Arg1})";
      }

      if (rule.BoolArg2)
      {
         return $"{raw} is null";
      }

      if (rule.TargetPropertyNullable == NullableKindSpec.NullableValue)
      {
         return $"{raw}.HasValue && ({raw}.Value == {rule.Arg1})";
      }

      if (rule.TargetPropertyCategory == ValueCategorySpec.String)
      {
         return $"string.Equals({raw}, {rule.Arg1}, global::System.StringComparison.Ordinal)";
      }

      return $"{raw} == {rule.Arg1}";
   }

   private static string BuildPopulatedExpression(
      string expr,
      WrapperKindSpec wrapper,
      NullableKindSpec nullable,
      ValueCategorySpec category,
      bool allowWhitespace,
      string? typeSafeIdUnderlyingTypeName = null)
   {
      if (wrapper != WrapperKindSpec.None)
      {
         if (nullable == NullableKindSpec.NullableValue)
         {
            return $"{expr}.HasValue && {expr}.Value.HasValue && !({BuildNonNullEmptyCheck($"{expr}.Value.Value", category, allowWhitespace, typeSafeIdUnderlyingTypeName)})";
         }

         if (nullable is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef)
         {
            return $"{expr}.HasValue && {expr}.Value is not null && !({BuildNonNullEmptyCheck($"{expr}.Value", category, allowWhitespace, typeSafeIdUnderlyingTypeName)})";
         }

         return $"{expr}.HasValue && !({BuildNonNullEmptyCheck($"{expr}.Value", category, allowWhitespace, typeSafeIdUnderlyingTypeName)})";
      }

      if (nullable == NullableKindSpec.NullableValue)
      {
         return $"{expr}.HasValue && !({BuildNonNullEmptyCheck($"{expr}.Value", category, allowWhitespace, typeSafeIdUnderlyingTypeName)})";
      }

      if (nullable is NullableKindSpec.NullableRef or NullableKindSpec.NonNullableRef or NullableKindSpec.ObliviousRef)
      {
         if (category == ValueCategorySpec.String)
         {
            return allowWhitespace ? $"!string.IsNullOrEmpty({expr})" : $"!string.IsNullOrWhiteSpace({expr})";
         }

         if (category == ValueCategorySpec.Other)
         {
            return $"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.IsPopulatedGeneric({expr}, {(allowWhitespace ? "true" : "false")})";
         }

         return $"{expr} is not null && !({BuildNonNullEmptyCheck(expr, category, allowWhitespace, typeSafeIdUnderlyingTypeName)})";
      }

      return $"!({BuildNonNullEmptyCheck(expr, category, allowWhitespace, typeSafeIdUnderlyingTypeName)})";
   }

   private static string BuildNonNullEmptyCheck(
      string expr,
      ValueCategorySpec category,
      bool allowWhitespace,
      string? typeSafeIdUnderlyingTypeName = null)
   {
      return category switch
      {
         ValueCategorySpec.String => allowWhitespace ? $"string.IsNullOrEmpty({expr})" : $"string.IsNullOrWhiteSpace({expr})",
         ValueCategorySpec.Guid => $"{expr} == global::System.Guid.Empty",
         ValueCategorySpec.TypeSafeIdGuid => $"{expr}.Value == global::System.Guid.Empty",
         ValueCategorySpec.TypeSafeIdSigned or ValueCategorySpec.TypeSafeIdUnsigned => $"{expr}.Value == 0",
         ValueCategorySpec.TypeSafeIdOther => typeSafeIdUnderlyingTypeName is not null
            ? $"global::System.Collections.Generic.EqualityComparer<{typeSafeIdUnderlyingTypeName}>.Default.Equals({expr}.Value, default)"
            : $"global::System.Collections.Generic.EqualityComparer<object>.Default.Equals({expr}.Value, default)",
         ValueCategorySpec.DateTime or ValueCategorySpec.DateTimeOffset or ValueCategorySpec.DateOnly or ValueCategorySpec.TimeSpan => $"{expr} == default",
         ValueCategorySpec.Array or ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory => $"{expr}.Length == 0",
         ValueCategorySpec.List or ValueCategorySpec.ReadOnlyList or ValueCategorySpec.Collection or ValueCategorySpec.Dictionary => $"{expr}.Count == 0",
         ValueCategorySpec.Enumerable => $"!global::Beskar.Validation.Helpers.ValidationCollectionHelpers.HasAny({expr})",
         _ => "false"
      };
   }

   private static string BuildLengthExpression(string expr, ValueCategorySpec category, byte stringLengthMode)
   {
      if (category == ValueCategorySpec.String)
      {
         return stringLengthMode == 0
            ? $"{expr}.Length"
            : $"global::Beskar.Validation.Helpers.ValidationStringHelpers.MeasureLength(global::System.MemoryExtensions.AsSpan({expr}), (global::Beskar.Validation.Contracts.Enums.StringLengthMode){stringLengthMode.ToString(CultureInfo.InvariantCulture)})";
      }

      return category switch
      {
         ValueCategorySpec.Array or ValueCategorySpec.ReadOnlyMemory or ValueCategorySpec.Memory => $"{expr}.Length",
         ValueCategorySpec.List or ValueCategorySpec.ReadOnlyList or ValueCategorySpec.Collection or ValueCategorySpec.Dictionary => $"{expr}.Count",
         _ => $"global::Beskar.Validation.Helpers.ValidationCollectionHelpers.CountFast({expr})"
      };
   }

   private static string BuildLiteralExpression(string literal, string typeName, ValueCategorySpec category)
   {
      return category switch
      {
         ValueCategorySpec.Decimal => $"{literal}m",
         ValueCategorySpec.Float => $"{literal}f",
         ValueCategorySpec.Double => $"{literal}d",
         ValueCategorySpec.Half => $"(global::System.Half)({literal}d)",
         ValueCategorySpec.SignedInt or ValueCategorySpec.TypeSafeIdSigned => $"({typeName})({literal})",
         ValueCategorySpec.UnsignedInt or ValueCategorySpec.TypeSafeIdUnsigned => $"({typeName})({literal}UL)",
         ValueCategorySpec.DateTime => $"global::System.DateTime.Parse(\"{ValidationGenerator.EscapeString(literal)}\", global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.RoundtripKind)",
         ValueCategorySpec.DateTimeOffset => $"global::System.DateTimeOffset.Parse(\"{ValidationGenerator.EscapeString(literal)}\", global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.AssumeUniversal)",
         ValueCategorySpec.DateOnly => $"global::System.DateOnly.ParseExact(\"{ValidationGenerator.EscapeString(literal)}\", \"yyyy-MM-dd\", global::System.Globalization.CultureInfo.InvariantCulture)",
         ValueCategorySpec.TimeOnly => $"global::System.TimeOnly.Parse(\"{ValidationGenerator.EscapeString(literal)}\", global::System.Globalization.CultureInfo.InvariantCulture)",
         ValueCategorySpec.TimeSpan => $"global::System.TimeSpan.Parse(\"{ValidationGenerator.EscapeString(literal)}\", global::System.Globalization.CultureInfo.InvariantCulture)",
         _ => literal
      };
   }

   private static string BuildAttemptedExpr(string valVar, bool isSensitive)
      => $"global::Beskar.Validation.Helpers.ValidationRuntimeHelpers.FormatAttempted(in {valVar}, context.IncludeAttemptedValues, {(isSensitive ? "true" : "false")})";

   private static void EmitAddError(
      ref CodeTextWriter writer,
      string propertyEsc,
      string code,
      string message,
      byte severity,
      string? ruleSet,
      string? attemptedExpr,
      bool isSensitive,
      string? min = null,
      string? max = null,
      string? target = null,
      string? extra = null,
      bool codeIsRawExpression = false)
   {
      var codeExpr = codeIsRawExpression ? code : $"\"{ValidationGenerator.EscapeString(code)}\"";
      var msgExpr = $"\"{ValidationGenerator.EscapeString(message)}\"";
      var sevExpr = $"(global::Beskar.Validation.Contracts.Enums.ValidationSeverity){severity.ToString(CultureInfo.InvariantCulture)}";
      var rsExpr = ruleSet is not null ? $"\"{ValidationGenerator.EscapeString(ruleSet)}\"" : "null";
      var attExpr = attemptedExpr ?? "null";
      var minExpr = min is not null ? $"\"{ValidationGenerator.EscapeString(min)}\"" : "null";
      var maxExpr = max is not null ? $"\"{ValidationGenerator.EscapeString(max)}\"" : "null";
      var tgtExpr = target is not null ? $"\"{ValidationGenerator.EscapeString(target)}\"" : "null";
      var extExpr = extra is not null ? $"\"{ValidationGenerator.EscapeString(extra)}\"" : "null";

      writer.WriteLineInterpolated($"context.AddError(\"{propertyEsc}\", {codeExpr}, {msgExpr}, {sevExpr}, {attExpr}, {rsExpr}, {minExpr}, {maxExpr}, {tgtExpr}, {extExpr}, {(isSensitive ? "true" : "false")});");
   }
}
