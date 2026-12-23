using System.Collections.Frozen;
using Beskar.Memory.Writers;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Localization;

/// <summary>
/// Thread-safe, reflection-free template localizer supporting multi-language message catalogs with placeholder substitution.
/// </summary>
public sealed class DictionaryValidationLocalizer : IValidationLocalizer
{
   private readonly FrozenDictionary<string, FrozenDictionary<string, string>> _catalog;
   private readonly string _fallbackLanguage;

   /// <summary>Initializes a new <see cref="DictionaryValidationLocalizer"/> from per-language code-to-template dictionaries.</summary>
   public DictionaryValidationLocalizer(
      IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> templatesByLanguage,
      string fallbackLanguage = "en")
   {
      ArgumentNullException.ThrowIfNull(templatesByLanguage);

      _fallbackLanguage = string.IsNullOrWhiteSpace(fallbackLanguage) ? "en" : fallbackLanguage;

      var outer = new Dictionary<string, FrozenDictionary<string, string>>(
         templatesByLanguage.Count,
         StringComparer.OrdinalIgnoreCase);

      foreach (var pair in templatesByLanguage)
      {
         ArgumentNullException.ThrowIfNull(pair.Value);
         outer[pair.Key] = pair.Value.ToFrozenDictionary(StringComparer.Ordinal);
      }

      _catalog = outer.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
   }

   /// <inheritdoc />
   public string Format(string language, string code, string defaultMessage, in ValidationMessageArgs args)
   {
      var template = ResolveTemplate(language, code);

      if (template is null)
      {
         return defaultMessage;
      }

      if (template.IndexOf('{') < 0)
      {
         return template;
      }

      return RenderTemplate(template.AsSpan(), in args);
   }

   private string? ResolveTemplate(string language, string code)
   {
      if (!string.IsNullOrWhiteSpace(language))
      {
         var lookup = _catalog.GetAlternateLookup<ReadOnlySpan<char>>();
         var current = language.AsSpan().Trim();

         while (!current.IsEmpty)
         {
            if (lookup.TryGetValue(current, out var exact)
               && exact.TryGetValue(code, out var match)
               && match is not null)
            {
               return match;
            }

            var lastDash = current.LastIndexOf('-');

            if (lastDash <= 0)
            {
               break;
            }

            current = current[..lastDash];
         }
      }

      if (_catalog.TryGetValue(_fallbackLanguage, out var fallback)
         && fallback.TryGetValue(code, out var fallbackMatch)
         && fallbackMatch is not null)
      {
         return fallbackMatch;
      }

      return null;
   }

   private static string RenderTemplate(ReadOnlySpan<char> template, in ValidationMessageArgs args)
   {
      var writer = new BufferWriter<char>(stackalloc char[256]);

      try
      {
         var pos = 0;

         while (pos < template.Length)
         {
            var open = template[pos..].IndexOf('{');

            if (open < 0)
            {
               writer.Write(template[pos..]);
               break;
            }

            if (open > 0)
            {
               writer.Write(template.Slice(pos, open));
            }

            var tokenStart = pos + open + 1;
            var closeRel = template[tokenStart..].IndexOf('}');

            if (closeRel < 0)
            {
               writer.Write(template[(pos + open)..]);
               break;
            }

            var innerOpen = template.Slice(tokenStart, closeRel).IndexOf('{');

            if (innerOpen >= 0)
            {
               writer.Write(template.Slice(pos + open, innerOpen + 1));
               pos = tokenStart + innerOpen;
               continue;
            }

            var token = template.Slice(tokenStart, closeRel);

            if (token.Equals("Property", StringComparison.Ordinal))
            {
               writer.Write((args.PropertyName ?? string.Empty).AsSpan());
            }
            else if (token.Equals("Path", StringComparison.Ordinal))
            {
               writer.Write((args.PropertyPath ?? string.Empty).AsSpan());
            }
            else if (token.Equals("Min", StringComparison.Ordinal))
            {
               writer.Write((args.Min ?? string.Empty).AsSpan());
            }
            else if (token.Equals("Max", StringComparison.Ordinal))
            {
               writer.Write((args.Max ?? string.Empty).AsSpan());
            }
            else if (token.Equals("Target", StringComparison.Ordinal))
            {
               writer.Write((args.Target ?? string.Empty).AsSpan());
            }
            else if (token.Equals("Extra", StringComparison.Ordinal))
            {
               writer.Write((args.Extra ?? string.Empty).AsSpan());
            }
            else
            {
               writer.Write(template.Slice(pos + open, closeRel + 2));
            }

            pos = tokenStart + closeRel + 1;
         }

         return new string(writer.WrittenSpan);
      }
      finally
      {
         writer.Dispose();
      }
   }
}
