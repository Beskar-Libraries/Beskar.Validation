using System.Text;
using System.Text.Json;
using Beskar.Validation.AspNetCore.DependencyInjection;
using Beskar.Validation.AspNetCore.Filters;
using Beskar.Validation.AspNetCore.Http;
using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Tests;

public sealed class AspNetCoreAuditEdgeTests
{
   [Test]
   public async Task EndpointFilterValidatesAllMatchingArgumentsAndAllowsNullUnrelatedEndpointArguments()
   {
      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      var nextCalled = 0;

      EndpointFilterDelegate next = _ =>
      {
         nextCalled++;
         return ValueTask.FromResult<object?>("OK");
      };

      var secondInvalidCtx = new DefaultEndpointFilterInvocationContext(
         new DefaultHttpContext(),
         new AsyncEmailCheckDto("valid@beskar.dev"),
         new AsyncEmailCheckDto("not-an-email"));

      var secondResult = await filter.InvokeAsync(secondInvalidCtx, next);

      await Assert.That(nextCalled).IsEqualTo(0);
      await Assert.That(secondResult is ValidationProblemResult).IsTrue();

      Func<string?, string> unrelatedHandler = static q => q ?? "none";
      var unrelatedEndpoint = new Endpoint(
         static _ => Task.CompletedTask,
         new EndpointMetadataCollection(unrelatedHandler.Method),
         "UnrelatedGet");

      var unrelatedHttp = new DefaultHttpContext();
      unrelatedHttp.SetEndpoint(unrelatedEndpoint);
      var unrelatedCtx = new DefaultEndpointFilterInvocationContext(unrelatedHttp, [null]);

      var unrelatedResult = await filter.InvokeAsync(unrelatedCtx, next);

      await Assert.That(nextCalled).IsEqualTo(1);
      await Assert.That(unrelatedResult).IsEqualTo("OK");
   }

   [Test]
   public async Task EndpointFilterAndTryReadJsonHonorDiDefaultsAndMergeOptions()
   {
      var services = new ServiceCollection();
      services.AddBeskarValidation(new ValidationOptions
      {
         TreatWarningsAsErrors = true
      });
      await using var provider = services.BuildServiceProvider();

      var http = new DefaultHttpContext { RequestServices = provider };
      var filter = new BeskarValidationEndpointFilter<WarningOnlyProfileDto>();
      var ctx = new DefaultEndpointFilterInvocationContext(http, new WarningOnlyProfileDto { Note = "hi" });

      var filterResult = await filter.InvokeAsync(ctx, static _ => ValueTask.FromResult<object?>("OK"));
      await Assert.That(filterResult is ValidationProblemResult).IsTrue();

      var mergeServices = new ServiceCollection();
      mergeServices.AddBeskarAspNetValidation(static o =>
      {
         o.ValidationOptions = new ValidationOptions
         {
            TreatWarningsAsErrors = true
         };
      });
      await using var mergeProvider = mergeServices.BuildServiceProvider();

      var jsonOptions = new JsonSerializerOptions
      {
         PropertyNameCaseInsensitive = true,
         PropertyNamingPolicy = JsonNamingPolicy.CamelCase
      };
      var typeInfo = new AuditAspNetJsonContext(jsonOptions).WarningOnlyProfileDto;

      var jsonHttp = new DefaultHttpContext { RequestServices = mergeProvider };
      jsonHttp.Request.ContentType = "application/json";
      jsonHttp.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{\"note\":\"hi\",\"strictCode\":\"OK\"}"));
      jsonHttp.Response.Body = new MemoryStream();

      var (isValid, _) = await jsonHttp.TryReadAndValidateJsonAsync(
         typeInfo,
         new ValidationOptions { RuleSet = "Strict" });

      await Assert.That(isValid).IsFalse();
   }

   [Test]
   public async Task EndpointFilterHonorsModelFailFastModeDuringAsyncValidation()
   {
      var dto = new FailFastAsyncDto { Name = "Mando" };
      var filter = new BeskarValidationEndpointFilter<FailFastAsyncDto>();
      var ctx = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), dto);

      var result = await filter.InvokeAsync(ctx, static _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(result is ValidationProblemResult).IsTrue();
      await Assert.That(dto.AsyncErrorsAttempted).IsEqualTo(1);
      await Assert.That(((ValidationProblemResult)result!).Failure.Count).IsEqualTo(1);
   }

   [Test]
   public async Task NullBodyAndMalformedJsonAreLocalizedAndNotifyObserver()
   {
      var observer = new AspNetRecordingObserver();
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["de"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.NullInstance] = "DE Koerper darf nicht null sein.",
            ["validation.json.malformed"] = "DE Ungueltiges JSON."
         }
      });

      var services = new ServiceCollection();
      services.AddSingleton<IValidationObserver>(observer);
      services.AddSingleton<IValidationLocalizer>(localizer);
      await using var provider = services.BuildServiceProvider();

      var nullHttp = new DefaultHttpContext { RequestServices = provider };
      nullHttp.Request.Headers.AcceptLanguage = "de";

      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      var nullResult = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(nullHttp, [null]),
         static _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(nullResult is ValidationProblemResult).IsTrue();
      await Assert.That(((ValidationProblemResult)nullResult!).Failure.FirstError.Message)
         .IsEqualTo("DE Koerper darf nicht null sein.");
      await Assert.That(observer.FailureCount).IsEqualTo(1);

      var malformedHttp = new DefaultHttpContext { RequestServices = provider };
      malformedHttp.Request.Headers.AcceptLanguage = "de";
      malformedHttp.Request.ContentType = "application/json";
      malformedHttp.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{bad"));
      var body = new MemoryStream();
      malformedHttp.Response.Body = body;

      var typeInfo = new AuditAspNetJsonContext(new JsonSerializerOptions()).WarningOnlyProfileDto;
      var (ok, _) = await malformedHttp.TryReadAndValidateJsonAsync(typeInfo);

      await Assert.That(ok).IsFalse();
      await Assert.That(Encoding.UTF8.GetString(body.ToArray())).Contains("DE Ungueltiges JSON.");
      await Assert.That(observer.FailureCount).IsEqualTo(2);
   }
}
