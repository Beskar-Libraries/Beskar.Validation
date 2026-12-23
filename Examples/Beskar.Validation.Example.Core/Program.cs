using System.Buffers;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Example.Core;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization;
using Beskar.Validation.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

var validCmd = new CreateAccountCommand(
   new CustomerId(Guid.CreateVersion7()),
   "din@beskar.dev",
   AccountTier.Enterprise,
   new ShippingAddress("42 Mandalor Plaza", "DE", "10115"),
   ["vip", "forge"]);

var okResult = validCmd.ValidateToResult();
Console.WriteLine($"1. Valid command -> Result.IsSuccess={okResult.IsSuccess}, Customer={okResult.Success!.CustomerId}");

var invalidCmd = new CreateAccountCommand(
   CustomerId.Empty,
   "not-valid",
   AccountTier.Unknown,
   new ShippingAddress("A", "XX", "!!"),
   ["dup", "DUP"]);

var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
{
   ["de"] = new Dictionary<string, string>
   {
      [ValidationErrorCodes.Email] = "{Property} muss eine gueltige E-Mail-Adresse sein.",
      [ValidationErrorCodes.Length] = "{Property} muss zwischen {Min} und {Max} Zeichen lang sein."
   }
});

var deOptions = new ValidationOptions { Language = "de-DE" };

using (var res = invalidCmd.Validate(in deOptions, localizer))
{
   var buf = new ArrayBufferWriter<byte>(512);
   res.WriteProblemDetailsJson(buf, new ValidationProblemOptions
   {
      Status = 422,
      Instance = "/api/accounts",
      IncludeViolations = true
   });

   Console.WriteLine("2. Localized RFC 7807 / RFC 9457 JSON:");
   Console.WriteLine(Encoding.UTF8.GetString(buf.WrittenSpan));
}

var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
jsonOptions.AddGeneratedValidationJsonConverters();

var patchJson = "{\"displayName\":\"Bo-Katan\",\"backupEmail\":null,\"seatLimit\":null}";
var patchModel = JsonSerializer.Deserialize(patchJson, new ExampleCoreJsonContext(jsonOptions).PatchAccountRequest)!;

using (var patchRes = patchModel.Validate())
{
   Console.WriteLine($"3. PATCH tri-state: DisplayName={patchModel.DisplayName.State}, BackupEmail={patchModel.BackupEmail.State}, SeatLimit={patchModel.SeatLimit.State}");
   Console.WriteLine($"   PATCH valid={patchRes.IsValid}, errors={patchRes.Count} ({patchRes.FirstError.PropertyPath}: {patchRes.FirstError.Code})");
}

var services = new ServiceCollection();
services.AddOptions<ServiceSettings>()
   .Configure(s =>
   {
      s.Endpoint = "https://api.beskar.dev";
      s.Workers = 8;
   })
   .ValidateBeskar();

await using var provider = services.BuildServiceProvider();
var settings = provider.GetRequiredService<IOptions<ServiceSettings>>().Value;
Console.WriteLine($"4. Validated IOptions<ServiceSettings>: Endpoint={settings.Endpoint}, Workers={settings.Workers}");
