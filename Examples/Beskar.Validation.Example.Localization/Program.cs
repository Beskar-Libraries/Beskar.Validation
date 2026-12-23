using System.Buffers;
using System.Text;
using Beskar.Localization.Contracts.Interfaces;
using Beskar.Localization.Contracts.Models;
using Beskar.Localization.DependencyInjection;
using Beskar.Localization.Runtime;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Example.Localization;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

Console.WriteLine("=== Beskar.Validation + Beskar.Localization Example ===");
Console.WriteLine();

var services = new ServiceCollection();

services
   .AddBeskarLocalization(opts => opts.EnablePseudoLocalization = true)
   .AddCatalog(ValidationMessages.Instance)
   .UseInMemoryOverrides(overrides =>
   {
      overrides.TrySetOverride(
         "de",
         ValidationErrorCodes.Email,
         "[Enterprise] Bitte geben Sie eine Firmen-{Property} an.",
         scopeId: "tenant-enterprise");
   });

services
   .AddBeskarValidation()
   .UseBeskarLocalization()
   .AddGeneratedValidators();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
   ValidateOnBuild = true,
   ValidateScopes = true
});

var validator = provider.GetRequiredService<IValidator<CreateSubscriptionRequest>>();
var accessor = provider.GetRequiredService<ILocalizationContextAccessor>();

var invalid = new CreateSubscriptionRequest(
   Email: "not-an-email",
   Tag: string.Empty,
   DisplayName: "Ab",
   WorkspaceSlug: "abc",
   SeatCount: 999,
   BirthDate: new DateOnly(2020, 1, 1));

Console.WriteLine("1. English (CLDR singular vs plural + localized field names):");
using (var enRes = validator.Validate(in invalid, new ValidationOptions { Language = "en" }))
{
   PrintErrors(in enRes);
}

Console.WriteLine();
Console.WriteLine("2. German (de-DE -> de fallback + RFC 7807 / RFC 9457 JSON):");
using (var deRes = validator.Validate(in invalid, new ValidationOptions { Language = "de-DE" }))
{
   var buf = new ArrayBufferWriter<byte>(512);
   deRes.WriteProblemDetailsJson(buf, new ValidationProblemOptions { Status = 422, Instance = "/api/subscriptions" });
   Console.WriteLine("   " + Encoding.UTF8.GetString(buf.WrittenSpan));
}

Console.WriteLine();
Console.WriteLine("3. Polish (CLDR 4-form plurals: 1 znak, 4 znaki, 5 znakow, 18 lat):");
using (var plRes = validator.Validate(in invalid, new ValidationOptions { Language = "pl" }))
{
   PrintErrors(in plRes);
}

Console.WriteLine();
Console.WriteLine("4. Ambient ILocalizationContextAccessor + per-tenant ScopeId override (no Language passed in ValidationOptions):");
var enterpriseContext = new LocalizationContext(LocaleTag.Parse("de-DE"), scopeId: "tenant-enterprise");

using (accessor.Push(enterpriseContext))
using (var tenantRes = validator.Validate(in invalid))
{
   PrintErrors(in tenantRes);
}

Console.WriteLine();
Console.WriteLine("5. Synthetic pseudo-locale (qps-ploc):");
using (var pseudoRes = validator.Validate(in invalid, new ValidationOptions { Language = "qps-ploc" }))
{
   Console.WriteLine($"   Email: {pseudoRes.FirstError.Message}");
}

static void PrintErrors(in PooledValidationResult result)
{
   for (var i = 0; i < result.Errors.Length; i++)
   {
      ref readonly var err = ref result.Errors[i];
      Console.WriteLine($"   - {err.PropertyPath} ({err.Code}): {err.Message}");
   }
}
