using System.Text;
using System.Text.Json;
using Beskar.Validation.AspNetCore.DependencyInjection;
using Beskar.Validation.AspNetCore.Filters;
using Beskar.Validation.AspNetCore.Http;
using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Tests;

public sealed class AspNetCoreComprehensiveTests
{
   [Test]
   public async Task BuildProblemOptionsHandlesCorrelationHeaderPathFlagsAndInvalidStatusFallback()
   {
      var http = new DefaultHttpContext();
      http.TraceIdentifier = "trace-default";
      http.Request.Path = "/api/v1/orders";
      http.Response.Headers["X-Correlation-Id"] = "corr-123";

      var opts = new AspNetValidationOptions
      {
         DefaultStatusCode = 0,
         TypeUri = "https://example.test/val",
         Title = "Custom Title",
         IncludeViolations = false,
         IncludeNonErrors = true,
         IncludeTraceId = true,
         IncludeInstance = true
      };

      var problem = opts.BuildProblemOptions(http);
      await Assert.That(problem.Status).IsEqualTo(StatusCodes.Status400BadRequest);
      await Assert.That(problem.Type).IsEqualTo("https://example.test/val");
      await Assert.That(problem.Title).IsEqualTo("Custom Title");
      await Assert.That(problem.TraceId).IsEqualTo("corr-123");
      await Assert.That(problem.Instance).IsEqualTo("/api/v1/orders");
      await Assert.That(problem.IncludeViolations).IsFalse();
      await Assert.That(problem.IncludeNonErrors).IsTrue();

      http.Response.Headers["X-Correlation-Id"] = "   ";
      var fallbackTrace = opts.BuildProblemOptions(http);
      await Assert.That(fallbackTrace.TraceId).IsEqualTo("trace-default");

      var minimalOpts = new AspNetValidationOptions
      {
         IncludeTraceId = false,
         IncludeInstance = false
      };

      var minimal = minimalOpts.BuildProblemOptions(http);
      await Assert.That(minimal.TraceId).IsNull();
      await Assert.That(minimal.Instance).IsNull();
   }

   [Test]
   [Arguments("de;Q=0.9, en;q=0.5", "DE email")]
   [Arguments("fr;q=abc, de;q=0.6, en;q=0.4", "DE email")]
   [Arguments("fr;q=1.5, de;q=0.6", "DE email")]
   [Arguments("fr;q=-0.2, de;q=0.6", "DE email")]
   [Arguments("fr;level=1;q=0.9, en;q=0.5", "FR email")]
   [Arguments("not_a_tag, de-AT;q=0.7", "DE email")]
   [Arguments("*, en;q=0.2", "EN email")]
   [Arguments("de;q=0, fr;q=0.0, en;q=0.1", "EN email")]
   [Arguments("   ,  , fr ", "FR email")]
   [Arguments("", "EN email")]
   public async Task AcceptLanguageParserHandlesWeightsParametersAndMalformedEntries(string acceptLanguage, string expectedMessage)
   {
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["en"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "EN email" },
         ["de"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "DE email" },
         ["fr"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "FR email" }
      });

      var services = new ServiceCollection();
      services.AddSingleton<IValidationLocalizer>(localizer);
      await using var provider = services.BuildServiceProvider();

      var http = new DefaultHttpContext { RequestServices = provider };

      if (!string.IsNullOrEmpty(acceptLanguage))
      {
         http.Request.Headers.AcceptLanguage = acceptLanguage;
      }

      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      var res = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(http, new AsyncEmailCheckDto("bad")),
         static _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(res is ValidationProblemResult).IsTrue();
      await Assert.That(((ValidationProblemResult)res!).Failure.FirstError.Message).IsEqualTo(expectedMessage);
   }

   [Test]
   public async Task AcceptLanguageRespectsNegotiateFlagAndExplicitLanguageOverride()
   {
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["en"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "EN email" },
         ["de"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "DE email" },
         ["fr"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "FR email" }
      });

      var services = new ServiceCollection();
      services.AddSingleton<IValidationLocalizer>(localizer);
      await using var provider = services.BuildServiceProvider();

      var http = new DefaultHttpContext { RequestServices = provider };
      http.Request.Headers.AcceptLanguage = "de";

      var noNegotiateFilter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>(new AspNetValidationOptions
      {
         NegotiateAcceptLanguage = false
      });

      var noNegResult = await noNegotiateFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(http, new AsyncEmailCheckDto("bad")),
         static _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(((ValidationProblemResult)noNegResult!).Failure.FirstError.Message).IsEqualTo("EN email");

      var explicitLangFilter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>(new AspNetValidationOptions
      {
         NegotiateAcceptLanguage = true,
         ValidationOptions = new ValidationOptions { Language = "fr" }
      });

      var explicitResult = await explicitLangFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(http, new AsyncEmailCheckDto("bad")),
         static _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(((ValidationProblemResult)explicitResult!).Failure.FirstError.Message).IsEqualTo("FR email");
   }

   [Test]
   public async Task EndpointFilterHandlesRejectNullBodyFalseValueTypesAndObjectParameters()
   {
      var allowNullFilter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>(new AspNetValidationOptions
      {
         RejectNullBody = false
      });

      var nullAllowed = await allowNullFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), [null]),
         static _ => ValueTask.FromResult<object?>("NEXT"));

      await Assert.That(nullAllowed).IsEqualTo("NEXT");

      var structFilter = new BeskarValidationEndpointFilter<StructBodyDto>();
      Func<StructBodyDto?, string> nullableStructHandler = static s => s.HasValue ? "VAL" : "NULL";
      var structEndpoint = new Endpoint(
         static _ => Task.CompletedTask,
         new EndpointMetadataCollection(nullableStructHandler.Method),
         "NullableStruct");

      var structNullHttp = new DefaultHttpContext();
      structNullHttp.SetEndpoint(structEndpoint);
      var structNullRes = await structFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(structNullHttp, [null]),
         static _ => ValueTask.FromResult<object?>("NULL-OK"));
      await Assert.That(structNullRes).IsEqualTo("NULL-OK");

      var structValidHttp = new DefaultHttpContext();
      structValidHttp.SetEndpoint(structEndpoint);
      var structValidRes = await structFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(structValidHttp, new StructBodyDto(5)),
         static _ => ValueTask.FromResult<object?>("VAL-OK"));
      await Assert.That(structValidRes).IsEqualTo("VAL-OK");

      var structInvalidHttp = new DefaultHttpContext();
      structInvalidHttp.SetEndpoint(structEndpoint);
      var structInvalidRes = await structFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(structInvalidHttp, new StructBodyDto(0)),
         static _ => ValueTask.FromResult<object?>("NO"));
      await Assert.That(structInvalidRes is ValidationProblemResult).IsTrue();

      var emailFilter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      Func<object?, string> objHandler = static o => o?.ToString() ?? "none";
      var objEndpoint = new Endpoint(
         static _ => Task.CompletedTask,
         new EndpointMetadataCollection(objHandler.Method),
         "ObjectParam");

      var objNullHttp = new DefaultHttpContext();
      objNullHttp.SetEndpoint(objEndpoint);
      var objNullRes = await emailFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(objNullHttp, [null]),
         static _ => ValueTask.FromResult<object?>("OBJ-NULL-OK"));
      await Assert.That(objNullRes).IsEqualTo("OBJ-NULL-OK");

      var objInvalidHttp = new DefaultHttpContext();
      objInvalidHttp.SetEndpoint(objEndpoint);
      var objInvalidRes = await emailFilter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(objInvalidHttp, new AsyncEmailCheckDto("bad")),
         static _ => ValueTask.FromResult<object?>("NO"));
      await Assert.That(objInvalidRes is ValidationProblemResult).IsTrue();
   }

   [Test]
   public async Task EndpointFilterShieldsThrowingObserverAndAbortsOnAsyncException()
   {
      var services = new ServiceCollection();
      services.AddSingleton<IValidationObserver>(new AspNetThrowingObserver());
      await using var provider = services.BuildServiceProvider();

      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();

      var syncHttp = new DefaultHttpContext { RequestServices = provider };
      var syncRes = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(syncHttp, new AsyncEmailCheckDto("bad")),
         static _ => ValueTask.FromResult<object?>("OK"));
      await Assert.That(syncRes is ValidationProblemResult).IsTrue();

      var asyncHttp = new DefaultHttpContext { RequestServices = provider };
      var asyncRes = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(asyncHttp, new AsyncEmailCheckDto("user@blocked.test")),
         static _ => ValueTask.FromResult<object?>("OK"));
      await Assert.That(asyncRes is ValidationProblemResult).IsTrue();

      var nullHttp = new DefaultHttpContext { RequestServices = provider };
      var nullRes = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(nullHttp, [null]),
         static _ => ValueTask.FromResult<object?>("OK"));
      await Assert.That(nullRes is ValidationProblemResult).IsTrue();

      var throwingFilter = new BeskarValidationEndpointFilter<ThrowingAsyncDto>();
      await Assert.ThrowsAsync<InvalidOperationException>(async () =>
         await throwingFilter.InvokeAsync(
            new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), new ThrowingAsyncDto()),
            static _ => ValueTask.FromResult<object?>("OK")));
   }

   [Test]
   public async Task ExplicitOptOutOverridesDiDefaultsInAspNetOptionsMerge()
   {
      var services = new ServiceCollection();
      services.AddBeskarValidation(new ValidationOptions
      {
         TreatWarningsAsErrors = true
      });
      services.AddBeskarAspNetValidation(static o =>
      {
         o.ValidationOptions = new ValidationOptions
         {
            TreatWarningsAsErrors = false
         };
      });
      await using var provider = services.BuildServiceProvider();

      var http = new DefaultHttpContext { RequestServices = provider };
      var filter = new BeskarValidationEndpointFilter<WarningOnlyProfileDto>();
      var res = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(http, new WarningOnlyProfileDto { Note = "hi" }),
         static _ => ValueTask.FromResult<object?>("PASSED"));

      await Assert.That(res).IsEqualTo("PASSED");
   }

   [Test]
   public async Task ValidationResultsAndTryReadJsonNullLiteralStreamProblemDetails()
   {
      var dto = new AsyncEmailCheckDto("bad");
      using var pooled = dto.Validate();
      var fromPooled = ValidationResults.Problem(in pooled);
      var fromFailure = ValidationResults.Problem(pooled.ToFailure(), new AspNetValidationOptions { DefaultStatusCode = 422 });

      var http1 = new DefaultHttpContext();
      var body1 = new MemoryStream();
      http1.Response.Body = body1;
      await fromPooled.ExecuteAsync(http1);
      await Assert.That(http1.Response.StatusCode).IsEqualTo(400);
      await Assert.That(Encoding.UTF8.GetString(body1.ToArray())).Contains(ValidationErrorCodes.Email);

      var http2 = new DefaultHttpContext();
      var body2 = new MemoryStream();
      http2.Response.Body = body2;
      await fromFailure.ExecuteAsync(http2);
      await Assert.That(http2.Response.StatusCode).IsEqualTo(422);

      var observer = new AspNetRecordingObserver();
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["de"] = new Dictionary<string, string>
         {
            [ValidationErrorCodes.NullInstance] = "DE Null-Koerper."
         }
      });

      var services = new ServiceCollection();
      services.AddSingleton<IValidationObserver>(observer);
      services.AddSingleton<IValidationLocalizer>(localizer);
      await using var provider = services.BuildServiceProvider();

      var nullJsonHttp = new DefaultHttpContext { RequestServices = provider };
      nullJsonHttp.Request.Headers.AcceptLanguage = "de";
      nullJsonHttp.Request.ContentType = "application/json";
      nullJsonHttp.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("null"));
      var nullBody = new MemoryStream();
      nullJsonHttp.Response.Body = nullBody;

      var typeInfo = new AuditAspNetJsonContext(new JsonSerializerOptions()).WarningOnlyProfileDto;
      var (ok, val) = await nullJsonHttp.TryReadAndValidateJsonAsync(typeInfo);

      await Assert.That(ok).IsFalse();
      await Assert.That(val).IsNull();
      await Assert.That(Encoding.UTF8.GetString(nullBody.ToArray())).Contains("DE Null-Koerper.");
      await Assert.That(observer.FailureCount).IsEqualTo(1);
   }

   [Test]
   public async Task TryReadAndValidateJsonHonorsFailFastAsyncModel()
   {
      var jsonOptions = new JsonSerializerOptions
      {
         PropertyNameCaseInsensitive = true,
         PropertyNamingPolicy = JsonNamingPolicy.CamelCase
      };
      var typeInfo = new AuditAspNetJsonContext(jsonOptions).FailFastAsyncDto;

      var http = new DefaultHttpContext();
      http.Request.ContentType = "application/json";
      http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{\"name\":\"Mando\"}"));
      var body = new MemoryStream();
      http.Response.Body = body;

      var (ok, _) = await http.TryReadAndValidateJsonAsync(typeInfo);
      await Assert.That(ok).IsFalse();

      using var doc = JsonDocument.Parse(body.ToArray());
      await Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength()).IsEqualTo(1);
   }
}
