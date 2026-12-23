using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Microsoft.Extensions.Options;

namespace Beskar.Validation.Options;

/// <summary>
/// Zero-reflection <see cref="IValidateOptions{TOptions}"/> bridge replacing reflection-based DataAnnotations for .NET configuration validation.
/// </summary>
public sealed class BeskarValidateOptions<TOptions> : IValidateOptions<TOptions>
   where TOptions : class, IStaticValidatable<TOptions>
{
   private readonly string? _name;
   private readonly IValidationLocalizer? _localizer;
   private readonly TimeProvider? _timeProvider;
   private readonly ValidationOptions _defaultOptions;

   /// <summary>Initializes a new <see cref="BeskarValidateOptions{TOptions}"/>.</summary>
   public BeskarValidateOptions(
      string? name = null,
      IValidationLocalizer? localizer = null,
      TimeProvider? timeProvider = null,
      ValidationOptions? defaultOptions = null)
   {
      _name = name;
      _localizer = localizer;
      _timeProvider = timeProvider;
      _defaultOptions = defaultOptions ?? ValidationOptions.Default;
   }

   /// <inheritdoc />
   public ValidateOptionsResult Validate(string? name, TOptions options)
   {
      if (_name is not null && !string.Equals(_name, name, StringComparison.Ordinal))
      {
         return ValidateOptionsResult.Skip;
      }

      if (options is null)
      {
         return ValidateOptionsResult.Fail($"Options '{typeof(TOptions).Name}' cannot be null.");
      }

      var effectiveOptions = _timeProvider is not null
         ? _defaultOptions with { TimeProvider = _timeProvider }
         : _defaultOptions;

      using var result = ValidationRunner.Validate(in options, in effectiveOptions, _localizer);

      if (result.IsValid)
      {
         return ValidateOptionsResult.Success;
      }

      var treatWarningsAsErrors = effectiveOptions.TreatWarningsAsErrors;
      var errors = result.Errors;
      var blockingCount = 0;

      for (var i = 0; i < errors.Length; i++)
      {
         var severity = errors[i].Severity;

         if (severity == ValidationSeverity.Error || (treatWarningsAsErrors && severity == ValidationSeverity.Warning))
         {
            blockingCount++;
         }
      }

      var messages = new string[blockingCount];
      var writeIndex = 0;

      for (var i = 0; i < errors.Length; i++)
      {
         ref readonly var err = ref errors[i];

         if (err.Severity != ValidationSeverity.Error
            && (!treatWarningsAsErrors || err.Severity != ValidationSeverity.Warning))
         {
            continue;
         }

         messages[writeIndex++] = string.IsNullOrEmpty(err.PropertyPath)
            ? $"{err.Code}: {err.Message}"
            : $"{err.PropertyPath} ({err.Code}): {err.Message}";
      }

      return ValidateOptionsResult.Fail(messages);
   }
}
