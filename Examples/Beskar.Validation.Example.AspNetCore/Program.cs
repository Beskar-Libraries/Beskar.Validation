using System.Text;
using System.Text.Json;
using Beskar.Validation.AspNetCore.DependencyInjection;
using Beskar.Validation.AspNetCore.Filters;
using Beskar.Validation.AspNetCore.Http;
using Beskar.Validation.Example.AspNetCore;
using Beskar.Validation.Generated;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseUrls("http://127.0.0.1:0");

builder.Services.ConfigureHttpJsonOptions(o =>
{
   o.SerializerOptions.TypeInfoResolverChain.Insert(0, AspNetExampleJsonContext.Default);
   o.SerializerOptions.AddGeneratedValidationJsonConverters();
});

builder.Services.AddBeskarAspNetValidation(o => o.DefaultStatusCode = StatusCodes.Status422UnprocessableEntity);

await using var app = builder.Build();

var patchJsonOptions = new JsonSerializerOptions
{
   PropertyNameCaseInsensitive = true,
   PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

patchJsonOptions.AddGeneratedValidationJsonConverters();
var patchTypeInfo = new AspNetExampleJsonContext(patchJsonOptions).PatchProductRequest;

app.MapPost("/api/products", (CreateProductRequest req) => Results.Created($"/api/products/{req.Sku}", req))
   .WithBeskarValidation<CreateProductRequest>();

app.MapPatch("/api/products/{sku}", async (string sku, HttpContext http) =>
{
   var (ok, patch) = await http.TryReadAndValidateJsonAsync(patchTypeInfo, ct: http.RequestAborted);

   if (!ok || patch is null)
   {
      return Results.Empty;
   }

   return Results.Ok($"Patched {sku}: Name={patch.Name.State}, Description={patch.Description.State}, Price={patch.Price.State}");
});

await app.StartAsync();

try
{
   var baseAddress = app.Urls.First();
   using var client = new HttpClient { BaseAddress = new Uri(baseAddress) };

   using var validPostBody = new StringContent("{\"sku\":\"beskar-ingot\",\"name\":\"Beskar Ingot\",\"price\":199.95}", Encoding.UTF8, "application/json");
   using var okPost = await client.PostAsync("/api/products", validPostBody);
   Console.WriteLine($"1. POST valid product -> {(int)okPost.StatusCode}");

   using var invalidPostBody = new StringContent("{\"sku\":\"BAD SKU\",\"name\":\"X\",\"price\":-1}", Encoding.UTF8, "application/json");
   using var badPost = await client.PostAsync("/api/products", invalidPostBody);
   Console.WriteLine($"2. POST invalid product -> {(int)badPost.StatusCode} ({badPost.Content.Headers.ContentType})");
   Console.WriteLine(await badPost.Content.ReadAsStringAsync());

   using var validPatchBody = new StringContent("{\"description\":null,\"price\":249.99}", Encoding.UTF8, "application/json");
   using var okPatch = await client.PatchAsync("/api/products/beskar-ingot", validPatchBody);
   Console.WriteLine($"3. PATCH clear description + update price -> {(int)okPatch.StatusCode}: {await okPatch.Content.ReadAsStringAsync()}");

   using var invalidPatchBody = new StringContent("{\"price\":null}", Encoding.UTF8, "application/json");
   using var badPatch = await client.PatchAsync("/api/products/beskar-ingot", invalidPatchBody);
   Console.WriteLine($"4. PATCH explicit null on non-nullable price -> {(int)badPatch.StatusCode}");
   Console.WriteLine(await badPatch.Content.ReadAsStringAsync());
}
finally
{
   await app.StopAsync();
}
