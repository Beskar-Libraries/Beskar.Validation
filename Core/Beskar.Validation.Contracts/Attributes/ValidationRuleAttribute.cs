using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Attributes;

/// <summary>
/// Base class for all compile-time validation rule attributes providing custom error codes, messages, severities, rule sets, and conditional guards.
/// </summary>
public abstract class ValidationRuleAttribute : Attribute
{
   /// <summary>Optional custom machine-readable error code overriding the rule default.</summary>
   public string? Code { get; init; }

   /// <summary>Optional custom error message overriding the rule default.</summary>
   public string? Message { get; init; }

   /// <summary>Severity assigned when this rule fails (defaults to <see cref="ValidationSeverity.Error"/>).</summary>
   public ValidationSeverity Severity { get; init; } = ValidationSeverity.Error;

   /// <summary>Optional rule set name; when specified, the rule executes only when <c>ValidationOptions.RuleSet</c> matches.</summary>
   public string? RuleSet { get; init; }

   /// <summary>Optional name of a <see cref="bool"/> property, field, or parameterless method on the declaring type that must evaluate to <see langword="true"/> for this rule to run.</summary>
   public string? When { get; init; }

   /// <summary>Optional name of a <see cref="bool"/> property, field, or parameterless method on the declaring type that must evaluate to <see langword="false"/> for this rule to run.</summary>
   public string? Unless { get; init; }
}
