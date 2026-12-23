using System.Globalization;
using System.Runtime.CompilerServices;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Helpers;

/// <summary>
/// Runtime support helpers called by generated validators for zero-boxing nested validation and invariant formatting.
/// </summary>
public static class ValidationRuntimeHelpers
{
   /// <summary>Checks whether a generic or opaque value is populated (rejecting null and empty/whitespace strings when <typeparamref name="T"/> is <see cref="string"/>).</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsPopulatedGeneric<T>(in T value, bool allowWhitespace)
   {
      if (value is null)
      {
         return false;
      }

      if (typeof(T) == typeof(string))
      {
         var str = Unsafe.As<T, string>(ref Unsafe.AsRef(in value));
         return allowWhitespace ? !string.IsNullOrEmpty(str) : !string.IsNullOrWhiteSpace(str);
      }

      if (value is string boxedStr)
      {
         return allowWhitespace ? !string.IsNullOrEmpty(boxedStr) : !string.IsNullOrWhiteSpace(boxedStr);
      }

      return true;
   }

   /// <summary>Validates a nested <see cref="IBeskarValidatable"/> value while tracking depth and pushing <paramref name="propertyName"/> onto the stack path.</summary>
   public static void ValidateNested<T>(in T value, ref ValidationContext context, string propertyName)
      where T : IBeskarValidatable
   {
      if (value is null || context.ShouldStop)
      {
         return;
      }

      if (!context.TryEnterDepth(propertyName))
      {
         return;
      }

      var memberScope = context.EnterNestedScope();
      context.PushProperty(propertyName);

      try
      {
         value.Validate(ref context);
      }
      finally
      {
         context.PopSegment();
         context.ExitNestedScope(memberScope);
         context.ExitDepth();
      }
   }

   /// <summary>Validates a nested <see cref="IBeskarValidatable"/> collection element at index <paramref name="index"/>.</summary>
   public static void ValidateNestedElement<T>(in T value, ref ValidationContext context, string propertyName, int index)
      where T : IBeskarValidatable
   {
      if (value is null || context.ShouldStop)
      {
         return;
      }

      context.PushIndex(index);

      if (!context.TryEnterDepth(string.Empty))
      {
         context.PopSegment();
         return;
      }

      var memberScope = context.EnterNestedScope();

      try
      {
         value.Validate(ref context);
      }
      finally
      {
         context.PopSegment();
         context.ExitNestedScope(memberScope);
         context.ExitDepth();
      }
   }

   /// <summary>Validates a nested <see cref="IBeskarValidatable"/> dictionary value under key <paramref name="key"/>.</summary>
   public static void ValidateNestedDictionaryValue<T>(in T value, ref ValidationContext context, string propertyName, string key)
      where T : IBeskarValidatable
   {
      if (value is null || context.ShouldStop)
      {
         return;
      }

      context.PushKey(key);

      if (!context.TryEnterDepth(string.Empty))
      {
         context.PopSegment();
         return;
      }

      var memberScope = context.EnterNestedScope();

      try
      {
         value.Validate(ref context);
      }
      finally
      {
         context.PopSegment();
         context.ExitNestedScope(memberScope);
         context.ExitDepth();
      }
   }

   /// <summary>Formats an attempted value using <see cref="CultureInfo.InvariantCulture"/> only when diagnostic value capture is enabled.</summary>
   public static string? FormatAttempted<T>(in T value, bool includeAttemptedValues, bool isSensitive)
   {
      if (!includeAttemptedValues)
      {
         return null;
      }

      if (isSensitive)
      {
         return "[REDACTED]";
      }

      if (value is null)
      {
         return "null";
      }

      if (value is string s)
      {
         return s;
      }

      if (value is IFormattable formattable)
      {
         return formattable.ToString(null, CultureInfo.InvariantCulture);
      }

      return value.ToString();
   }
}
