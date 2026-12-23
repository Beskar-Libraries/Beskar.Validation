using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Contracts.Interfaces;

/// <summary>
/// Static abstract validation contract allowing zero-boxing generic dispatch on both class and struct models.
/// </summary>
public interface IStaticValidatable<TSelf> : IBeskarValidatable
   where TSelf : IStaticValidatable<TSelf>
{
   /// <summary>Default failure mode configured via <c>[Validate(DefaultFailureMode = ...)]</c>.</summary>
   public static virtual ValidationFailureMode DefaultFailureMode => ValidationFailureMode.CollectAll;

   /// <summary>Validates <paramref name="instance"/> into <paramref name="context"/> without boxing value types.</summary>
   public static abstract void Validate(in TSelf instance, ref ValidationContext context);
}
