using System.Text.Json.Serialization;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate(UseJsonPropertyNames = true)]
[AtLeastOneRequired(nameof(PrimaryEmail), nameof(BackupPhone))]
public sealed partial class NamedGroupAndOtherIdModel
{
   [Required, NotEmpty, ValidTypeSafeId]
   public DateKeyId Key { get; init; } = new(new DateOnly(2026, 12, 23));

   [JsonPropertyName("primary_email")]
   public string? PrimaryEmail { get; init; }

   [ValidationName("backup_phone")]
   public string? BackupPhone { get; init; }
}
