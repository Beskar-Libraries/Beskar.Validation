using System.Globalization;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Helpers;
using Microsoft.AspNetCore.Http;

namespace Beskar.Validation.AspNetCore.Options;

/// <summary>
/// Configuration for ASP.NET Core RFC 7807 / RFC 9457 validation problem responses and Minimal API filters.
/// </summary>
public sealed class AspNetValidationOptions
{
   private const int MaxAcceptLanguageEntries = 16;

   private ValidationOptions _validationOptions = ValidationOptions.Default;

   /// <summary>HTTP status code emitted for validation failures (defaults to 400 Bad Request).</summary>
   public int DefaultStatusCode { get; set; } = StatusCodes.Status400BadRequest;

   /// <summary>RFC 7807 problem type URI.</summary>
   public string TypeUri { get; set; } = ValidationProblemOptions.DefaultType;

   /// <summary>RFC 7807 problem title.</summary>
   public string Title { get; set; } = ValidationProblemOptions.DefaultTitle;

   /// <summary>When <see langword="true"/> (default), emits the structured RFC 9457 <c>violations</c> array alongside grouped <c>errors</c>.</summary>
   public bool IncludeViolations { get; set; } = true;

   /// <summary>When <see langword="true"/> (default), populates <c>traceId</c> from <c>X-Correlation-Id</c> or <c>HttpContext.TraceIdentifier</c>.</summary>
   public bool IncludeTraceId { get; set; } = true;

   /// <summary>When <see langword="true"/> (default), populates <c>instance</c> from <c>HttpRequest.Path</c>.</summary>
   public bool IncludeInstance { get; set; } = true;

   /// <summary>When <see langword="true"/>, includes warnings and info entries alongside blocking errors.</summary>
   public bool IncludeNonErrors { get; set; }

   /// <summary>When <see langword="true"/>, includes raw <c>JsonException.Message</c> details in malformed-JSON responses (defaults to <see langword="false"/> to prevent internal schema leakage).</summary>
   public bool ExposeJsonExceptionDetails { get; set; }

   /// <summary>When <see langword="true"/> (default), Minimal API endpoint filters fail closed with HTTP 400 when a reference-type request body argument is <see langword="null"/>.</summary>
   public bool RejectNullBody { get; set; } = true;

   /// <summary>When <see langword="true"/> (default), negotiates the validation language from the incoming <c>Accept-Language</c> header when no explicit language is configured.</summary>
   public bool NegotiateAcceptLanguage { get; set; } = true;

   /// <summary>Default validation engine options applied by endpoint filters and HTTP binding helpers.</summary>
   public ValidationOptions ValidationOptions
   {
      get => _validationOptions;
      set
      {
         _validationOptions = value;
         HasExplicitValidationOptions = true;
      }
   }

   internal bool HasExplicitValidationOptions { get; private set; }

   /// <summary>Builds per-request <see cref="ValidationProblemOptions"/> populated from <paramref name="httpContext"/>.</summary>
   public ValidationProblemOptions BuildProblemOptions(HttpContext httpContext)
   {
      ArgumentNullException.ThrowIfNull(httpContext);

      string? traceId = null;

      if (IncludeTraceId)
      {
         traceId = httpContext.Response.Headers.TryGetValue("X-Correlation-Id", out var corr)
            && corr.Count > 0
            && !string.IsNullOrWhiteSpace(corr[0])
            ? corr[0]
            : httpContext.TraceIdentifier;
      }

      var instance = IncludeInstance && httpContext.Request.Path.HasValue
         ? httpContext.Request.Path.Value
         : null;

      return new ValidationProblemOptions
      {
         Type = TypeUri,
         Title = Title,
         Status = DefaultStatusCode > 0 ? DefaultStatusCode : StatusCodes.Status400BadRequest,
         Instance = instance,
         TraceId = traceId,
         IncludeViolations = IncludeViolations,
         IncludeNonErrors = IncludeNonErrors
      };
   }

   internal static string? TryExtractPrimaryLanguage(HttpContext httpContext)
   {
      var header = httpContext.Request.Headers.AcceptLanguage;

      if (header.Count == 0)
      {
         return null;
      }

      var bestQuality = -1.0;
      var bestTag = ReadOnlySpan<char>.Empty;
      var inspected = 0;

      for (var h = 0; h < header.Count && inspected < MaxAcceptLanguageEntries; h++)
      {
         var raw = header[h];

         if (string.IsNullOrWhiteSpace(raw))
         {
            continue;
         }

         var remaining = raw.AsSpan();

         while (!remaining.IsEmpty && inspected < MaxAcceptLanguageEntries)
         {
            inspected++;
            var comma = remaining.IndexOf(',');
            var entry = comma < 0 ? remaining : remaining[..comma];
            remaining = comma < 0 ? ReadOnlySpan<char>.Empty : remaining[(comma + 1)..];

            var semi = entry.IndexOf(';');
            var tag = (semi < 0 ? entry : entry[..semi]).Trim();

            if (tag.IsEmpty || tag.SequenceEqual("*".AsSpan()) || !ValidationStringHelpers.IsValidBcp47Language(tag))
            {
               continue;
            }

            var quality = 1.0;

            if (semi >= 0 && !TryParseQuality(entry[(semi + 1)..], out quality))
            {
               continue;
            }

            if (quality <= 0.0)
            {
               continue;
            }

            if (quality > bestQuality)
            {
               bestQuality = quality;
               bestTag = tag;
            }
         }
      }

      return bestTag.IsEmpty ? null : new string(bestTag);
   }

   private static bool TryParseQuality(ReadOnlySpan<char> parameters, out double quality)
   {
      quality = 1.0;
      var remaining = parameters;

      while (!remaining.IsEmpty)
      {
         var semi = remaining.IndexOf(';');
         var part = (semi < 0 ? remaining : remaining[..semi]).Trim();
         remaining = semi < 0 ? ReadOnlySpan<char>.Empty : remaining[(semi + 1)..];

         if (part.Length >= 2 && (part[0] == 'q' || part[0] == 'Q'))
         {
            var eq = part.IndexOf('=');

            if (eq <= 0 || !part[..eq].Trim().SequenceEqual(part[..1]))
            {
               continue;
            }

            var valueSpan = part[(eq + 1)..].Trim();

            if (!double.TryParse(valueSpan, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed)
               || !double.IsFinite(parsed)
               || parsed < 0.0
               || parsed > 1.0)
            {
               return false;
            }

            quality = parsed;
            return true;
         }
      }

      return true;
   }
}
