using System.Globalization;
using Beskar.Localization.Contracts.Interfaces;
using Beskar.Localization.Contracts.Models;
using Beskar.Memory.Owners;
using Beskar.Memory.Pools;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Localization.Internal;
using Beskar.Validation.Localization.Options;

namespace Beskar.Validation.Localization.Localizers;

/// <summary>
/// Zero-reflection <see cref="IValidationLocalizer"/> backed by <c>Beskar.Localization</c> compiled catalogs, CLDR plurals,
/// localized field display names, ambient locale context, and per-tenant runtime overrides.
/// </summary>
public sealed class CatalogValidationLocalizer : IValidationLocalizer
{
   private const int StackKeyCapacity = 128;

   private static readonly ObjectPool<PooledCharBufferWriter> WriterPool = new(new ObjectPoolOptions<PooledCharBufferWriter>
   {
      FactoryFunc = static () => new PooledCharBufferWriter(256),
      ReturnFunc = static writer =>
      {
         writer.Reset();
         return true;
      },
      MaxSize = 64,
      InitialSize = 0
   });

   private readonly ILocalizationFormatter _formatter;
   private readonly ILocalizationContextAccessor? _contextAccessor;
   private readonly ValidationLocalizationOptions _options;
   private readonly IValidationLocalizer? _fallback;

   /// <summary>Initializes a new <see cref="CatalogValidationLocalizer"/>.</summary>
   public CatalogValidationLocalizer(
      ILocalizationFormatter formatter,
      ILocalizationContextAccessor? contextAccessor = null,
      ValidationLocalizationOptions? options = null,
      IValidationLocalizer? fallback = null)
   {
      ArgumentNullException.ThrowIfNull(formatter);

      _formatter = formatter;
      _contextAccessor = contextAccessor;
      _options = options ?? new ValidationLocalizationOptions();
      _fallback = fallback;
   }

   /// <inheritdoc />
   public string Format(string language, string code, string defaultMessage, in ValidationMessageArgs args)
   {
      if (string.IsNullOrWhiteSpace(code))
      {
         return defaultMessage;
      }

      var ambient = _options.UseAmbientContext ? _contextAccessor?.Current : null;

      var resolvedLanguage = !string.IsNullOrWhiteSpace(language)
         ? language.Trim()
         : ambient is not null && !ambient.Locale.IsEmpty
            ? ambient.Locale.Canonical
            : string.Empty;

      var localeSpan = resolvedLanguage.AsSpan();

      var scopeSpan = !string.IsNullOrEmpty(ambient?.ScopeId)
         ? ambient.ScopeId.AsSpan()
         : (_options.DefaultScopeId ?? string.Empty).AsSpan();

      var propertyDisplay = ResolveFieldName(args.PropertyName, localeSpan, scopeSpan);
      var targetDisplay = args.Target is not null ? ResolveFieldName(args.Target, localeSpan, scopeSpan) : null;

      LocalizationArgumentBuffer argBuffer = default;
      var argCount = 0;

      argBuffer[argCount++] = LocalizationArgument.String("Property", propertyDisplay);
      argBuffer[argCount++] = LocalizationArgument.String("Path", args.PropertyPath ?? string.Empty);

      if (args.Min is not null)
      {
         argBuffer[argCount++] = CreateBoundArgument("Min", args.Min);
      }

      if (args.Max is not null)
      {
         argBuffer[argCount++] = CreateBoundArgument("Max", args.Max);
      }

      if (targetDisplay is not null)
      {
         argBuffer[argCount++] = LocalizationArgument.String("Target", targetDisplay);
      }

      if (args.Extra is not null)
      {
         argBuffer[argCount++] = CreateBoundArgument("Extra", args.Extra);
      }

      ReadOnlySpan<LocalizationArgument> argSpan = ((ReadOnlySpan<LocalizationArgument>)argBuffer)[..argCount];
      var writer = WriterPool.Get(factoryFunc: null);

      try
      {
         if (TryWriteWithPrefix(localeSpan, _options.KeyPrefix, code, argSpan, writer, scopeSpan))
         {
            return new string(writer.WrittenSpan);
         }
      }
      finally
      {
         WriterPool.Return(writer);
      }

      return _fallback is not null
         ? _fallback.Format(resolvedLanguage, code, defaultMessage, in args) ?? defaultMessage
         : defaultMessage;
   }

   private string ResolveFieldName(string? rawName, ReadOnlySpan<char> localeSpan, ReadOnlySpan<char> scopeSpan)
   {
      if (string.IsNullOrEmpty(rawName)
         || !_options.LocalizePropertyNames
         || string.IsNullOrEmpty(_options.FieldKeyPrefix))
      {
         return rawName ?? string.Empty;
      }

      var fieldLocale = IsPseudoLocale(localeSpan) ? ReadOnlySpan<char>.Empty : localeSpan;
      var writer = WriterPool.Get(factoryFunc: null);

      try
      {
         if (TryWriteWithPrefix(fieldLocale, _options.FieldKeyPrefix, rawName, [], writer, scopeSpan)
            && writer.WrittenSpan.Length > 0)
         {
            return new string(writer.WrittenSpan);
         }
      }
      finally
      {
         WriterPool.Return(writer);
      }

      return rawName;
   }

   private static bool IsPseudoLocale(ReadOnlySpan<char> locale)
      => locale.Equals("qps-ploc", StringComparison.OrdinalIgnoreCase)
         || locale.Equals("qps-plocm", StringComparison.OrdinalIgnoreCase)
         || locale.Equals("en-XA", StringComparison.OrdinalIgnoreCase)
         || locale.Equals("ar-XB", StringComparison.OrdinalIgnoreCase);

   private bool TryWriteWithPrefix(
      ReadOnlySpan<char> localeSpan,
      string? prefix,
      string suffix,
      ReadOnlySpan<LocalizationArgument> arguments,
      PooledCharBufferWriter writer,
      ReadOnlySpan<char> scopeSpan)
   {
      if (string.IsNullOrEmpty(prefix))
      {
         return _formatter.TryWrite(localeSpan, suffix.AsSpan(), arguments, writer, _options.EscapeMode, scopeSpan);
      }

      var totalLen = prefix.Length + suffix.Length;
      Span<char> stackBuf = stackalloc char[StackKeyCapacity];
      SpanOwner<char> rented = default;

      try
      {
         var dest = totalLen <= stackBuf.Length
            ? stackBuf[..totalLen]
            : (rented = SpanOwner<char>.Allocate(totalLen)).Span;

         prefix.AsSpan().CopyTo(dest);
         suffix.AsSpan().CopyTo(dest[prefix.Length..]);

         return _formatter.TryWrite(localeSpan, dest, arguments, writer, _options.EscapeMode, scopeSpan);
      }
      finally
      {
         rented.Dispose();
      }
   }

   private LocalizationArgument CreateBoundArgument(string name, string raw)
   {
      if (_options.ParseNumericArguments)
      {
         if (long.TryParse(raw.AsSpan(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var intVal))
         {
            return LocalizationArgument.Int64(name, intVal);
         }

         if (decimal.TryParse(raw.AsSpan(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var decVal))
         {
            return LocalizationArgument.Decimal(name, decVal);
         }
      }

      return LocalizationArgument.String(name, raw);
   }
}
