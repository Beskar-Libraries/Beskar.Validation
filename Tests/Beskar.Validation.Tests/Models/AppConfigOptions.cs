using Beskar.Validation.Contracts.Attributes;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class AppConfigOptions
{
   [Required, Url(UriConstraintKind.HttpsOnly)]
   public string ApiBaseUrl { get; set; } = string.Empty;

   [Range(1, 128)]
   public int MaxConcurrency { get; set; }

   [Range("00:00:01", "00:05:00")]
   public TimeSpan RequestTimeout { get; set; }
}
