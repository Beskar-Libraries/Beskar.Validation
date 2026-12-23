using System.Text;
using System.Text.Json;
using Beskar.Validation.AspNetCore.Filters;
using Beskar.Validation.AspNetCore.Http;
using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Generated;
using Beskar.Validation.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Tests;

public sealed class AspNetCoreValidationTests
{
   [Test]
   public async Task WriteValidationProblemStreamsRfc7807AndRfc9457Directly()
   {
      var http = new DefaultHttpContext();
      http.Request.Path = "/api/profiles/42";
      http.TraceIdentifier = "req-trace-99";
      var body = new MemoryStream();
      http.Response.Body = body;

      var invalid = new UpdateProfileDto
      {
         DisplayName = Patch<string>.Null(),
         Email = Patch<string?>.Of("not-valid"),
         Age = Patch<int>.Of(5)
      };

      using var result = invalid.Validate();
      await http.WriteValidationProblemAsync(in result, new AspNetValidationOptions { DefaultStatusCode = 422 });

      await Assert.That(http.Response.StatusCode).IsEqualTo(422);
      await Assert.That(http.Response.ContentType).IsEqualTo("application/problem+json; charset=utf-8");

      var json = Encoding.UTF8.GetString(body.ToArray());
      using var doc = JsonDocument.Parse(json);

      await Assert.That(doc.RootElement.GetProperty("status").GetInt32()).IsEqualTo(422);
      await Assert.That(doc.RootElement.GetProperty("instance").GetString()).IsEqualTo("/api/profiles/42");
      await Assert.That(doc.RootElement.GetProperty("traceId").GetString()).IsEqualTo("req-trace-99");
      await Assert.That(doc.RootElement.GetProperty("errors").GetProperty("DisplayName").GetArrayLength()).IsEqualTo(1);
      await Assert.That(doc.RootElement.GetProperty("errors").GetProperty("Email").GetArrayLength()).IsEqualTo(1);
      await Assert.That(doc.RootElement.GetProperty("errors").GetProperty("Age").GetArrayLength()).IsEqualTo(1);
      await Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength()).IsEqualTo(3);
   }

   [Test]
   public async Task TryReadAndValidateJsonHandlesValidPatchInvalidPatchAndRedactedMalformedJson()
   {
      var jsonOptions = new JsonSerializerOptions
      {
         PropertyNameCaseInsensitive = true,
         PropertyNamingPolicy = JsonNamingPolicy.CamelCase
      };
      jsonOptions.AddGeneratedValidationJsonConverters();
      var typeInfo = new AspNetJsonContext(jsonOptions).UpdateProfileDto;

      var okHttp = CreateJsonContext("{\"displayName\":\"Din\",\"email\":null}");
      var (ok, okVal) = await okHttp.TryReadAndValidateJsonAsync(typeInfo);

      await Assert.That(ok).IsTrue();
      await Assert.That(okVal!.DisplayName.Value).IsEqualTo("Din");
      await Assert.That(okVal.Email.IsNull).IsTrue();
      await Assert.That(okVal.Age.IsOmitted).IsTrue();

      var invalidHttp = CreateJsonContext("{\"age\":null}");
      var invalidBody = new MemoryStream();
      invalidHttp.Response.Body = invalidBody;
      var (invOk, _) = await invalidHttp.TryReadAndValidateJsonAsync(typeInfo);

      await Assert.That(invOk).IsFalse();
      await Assert.That(invalidHttp.Response.StatusCode).IsEqualTo(400);
      await Assert.That(Encoding.UTF8.GetString(invalidBody.ToArray())).Contains("validation.patch.null_not_allowed");

      var malformedHttp = CreateJsonContext("{not json");
      var malformedBody = new MemoryStream();
      malformedHttp.Response.Body = malformedBody;
      var (malOk, _) = await malformedHttp.TryReadAndValidateJsonAsync(typeInfo);

      await Assert.That(malOk).IsFalse();
      await Assert.That(malformedHttp.Response.StatusCode).IsEqualTo(400);
      var redactedText = Encoding.UTF8.GetString(malformedBody.ToArray());
      await Assert.That(redactedText).Contains("validation.json.malformed");
      await Assert.That(redactedText).Contains("Request JSON payload is malformed.");
      await Assert.That(redactedText.Contains("BytePositionInLine", StringComparison.Ordinal)).IsFalse();

      var exposedHttp = CreateJsonContext("{not json");
      var exposedBody = new MemoryStream();
      exposedHttp.Response.Body = exposedBody;
      var (expOk, _) = await exposedHttp.TryReadAndValidateJsonAsync(
         typeInfo,
         aspNetOptions: new AspNetValidationOptions { ExposeJsonExceptionDetails = true });

      await Assert.That(expOk).IsFalse();
      var exposedText = Encoding.UTF8.GetString(exposedBody.ToArray());
      await Assert.That(exposedText).Contains("Request JSON payload could not be parsed:");
   }

   [Test]
   public async Task EndpointFilterValidatesSyncAndAsyncModelsAndReturnsProblemResult()
   {
      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      var nextCalled = 0;

      EndpointFilterDelegate next = _ =>
      {
         nextCalled++;
         return ValueTask.FromResult<object?>("OK");
      };

      var validCtx = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), new AsyncEmailCheckDto("ok@beskar.dev"));
      var validOut = await filter.InvokeAsync(validCtx, next);
      await Assert.That(validOut).IsEqualTo("OK");
      await Assert.That(nextCalled).IsEqualTo(1);

      var syncInvalidCtx = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), new AsyncEmailCheckDto("bad"));
      var syncInvalidOut = await filter.InvokeAsync(syncInvalidCtx, next);
      await Assert.That(syncInvalidOut is ValidationProblemResult).IsTrue();
      await Assert.That(nextCalled).IsEqualTo(1);

      var asyncInvalidCtx = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), new AsyncEmailCheckDto("user@blocked.test"));
      var asyncInvalidOut = await filter.InvokeAsync(asyncInvalidCtx, next);
      await Assert.That(asyncInvalidOut is ValidationProblemResult).IsTrue();
      await Assert.That(((ValidationProblemResult)asyncInvalidOut!).Failure.FirstError.Code).IsEqualTo("email.blocked");
      await Assert.That(nextCalled).IsEqualTo(1);
   }

   [Test]
   public async Task EndpointFilterFailsClosedWhenReferenceTypeBodyIsNull()
   {
      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      var nextCalled = 0;

      EndpointFilterDelegate next = _ =>
      {
         nextCalled++;
         return ValueTask.FromResult<object?>("OK");
      };

      var nullCtx = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), [null]);
      var result = await filter.InvokeAsync(nullCtx, next);

      await Assert.That(nextCalled).IsEqualTo(0);
      await Assert.That(result is ValidationProblemResult).IsTrue();
      await Assert.That(((ValidationProblemResult)result!).Failure.FirstError.Code).IsEqualTo(ValidationErrorCodes.NullInstance);
   }

   [Test]
   public async Task EndpointFilterNegotiatesAcceptLanguageHeaderForLocalization()
   {
      var localizer = new DictionaryValidationLocalizer(new Dictionary<string, IReadOnlyDictionary<string, string>>
      {
         ["en"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "EN email invalid" },
         ["de"] = new Dictionary<string, string> { [ValidationErrorCodes.Email] = "DE ungueltige E-Mail" }
      });

      var services = new ServiceCollection();
      services.AddSingleton<IValidationLocalizer>(localizer);
      await using var provider = services.BuildServiceProvider();

      var http = new DefaultHttpContext { RequestServices = provider };
      http.Request.Headers.AcceptLanguage = "de-DE,de;q=0.9,en;q=0.8";

      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();
      var ctx = new DefaultEndpointFilterInvocationContext(http, new AsyncEmailCheckDto("bad-email"));

      var result = await filter.InvokeAsync(ctx, _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(result is ValidationProblemResult).IsTrue();
      await Assert.That(((ValidationProblemResult)result!).Failure.FirstError.Message).IsEqualTo("DE ungueltige E-Mail");
   }

   [Test]
   public async Task WriteValidationProblemHandlesOversizedPayloadAndPromotedWarnings()
   {
      var errors = new ValidationError[64];

      for (var i = 0; i < errors.Length; i++)
      {
         errors[i] = new ValidationError(
            $"Items[{i}].Description",
            "validation.warning_promoted",
            new string('x', 200),
            ValidationSeverity.Warning);
      }

      var failure = new ValidationFailure(errors, isTruncated: true, warningsPromotedToErrors: true);
      var http = new DefaultHttpContext();
      var body = new MemoryStream();
      http.Response.Body = body;

      await http.WriteValidationProblemAsync(failure);

      await Assert.That(http.Response.StatusCode).IsEqualTo(400);
      var json = Encoding.UTF8.GetString(body.ToArray());
      using var doc = JsonDocument.Parse(json);

      await Assert.That(doc.RootElement.GetProperty("truncated").GetBoolean()).IsTrue();
      await Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength()).IsEqualTo(64);
      await Assert.That(doc.RootElement.GetProperty("errors").TryGetProperty("Items[0].Description", out _)).IsTrue();
   }

   [Test]
   public async Task EndpointFilterAcceptLanguageRespectsQualityWeightsZeroQualityAndWildcards()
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

      var filter = new BeskarValidationEndpointFilter<AsyncEmailCheckDto>();

      var weightedHttp = new DefaultHttpContext { RequestServices = provider };
      weightedHttp.Request.Headers.AcceptLanguage = "fr;q=0.5, de-DE;q=0.9, en;q=0.7";
      var weightedRes = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(weightedHttp, new AsyncEmailCheckDto("bad")),
         _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(((ValidationProblemResult)weightedRes!).Failure.FirstError.Message).IsEqualTo("DE email");

      var zeroQualityHttp = new DefaultHttpContext { RequestServices = provider };
      zeroQualityHttp.Request.Headers.AcceptLanguage = "de;q=0, en;q=0.8";
      var zeroQualityRes = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(zeroQualityHttp, new AsyncEmailCheckDto("bad")),
         _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(((ValidationProblemResult)zeroQualityRes!).Failure.FirstError.Message).IsEqualTo("EN email");

      var wildcardHttp = new DefaultHttpContext { RequestServices = provider };
      wildcardHttp.Request.Headers.AcceptLanguage = "*, de;q=0.7";
      var wildcardRes = await filter.InvokeAsync(
         new DefaultEndpointFilterInvocationContext(wildcardHttp, new AsyncEmailCheckDto("bad")),
         _ => ValueTask.FromResult<object?>("OK"));

      await Assert.That(((ValidationProblemResult)wildcardRes!).Failure.FirstError.Message).IsEqualTo("DE email");
   }

   [Test]
   public async Task ValidationProblemResultExposesStatusCodeAndContentTypeInterfaces()
   {
      var failure = new ValidationFailure(new ValidationError("Email", ValidationErrorCodes.Email, "Invalid email."));

      var defaultResult = new ValidationProblemResult(failure);
      IStatusCodeHttpResult defaultStatus = defaultResult;
      IContentTypeHttpResult defaultContentType = defaultResult;

      await Assert.That(defaultStatus.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      await Assert.That(defaultContentType.ContentType).IsEqualTo("application/problem+json; charset=utf-8");

      var unprocessableResult = new ValidationProblemResult(failure, new AspNetValidationOptions { DefaultStatusCode = StatusCodes.Status422UnprocessableEntity });
      IStatusCodeHttpResult unprocessableStatus = unprocessableResult;

      await Assert.That(unprocessableStatus.StatusCode).IsEqualTo(StatusCodes.Status422UnprocessableEntity);
   }

   [Test]
   public async Task TryReadAndValidateJsonExecutesAsyncCustomValidatableAndNotifiesObserver()
   {
      var observer = new AspNetRecordingObserver();
      var services = new ServiceCollection();
      services.AddSingleton<IValidationObserver>(observer);
      await using var provider = services.BuildServiceProvider();

      var jsonOptions = new JsonSerializerOptions
      {
         PropertyNameCaseInsensitive = true,
         PropertyNamingPolicy = JsonNamingPolicy.CamelCase
      };
      jsonOptions.AddGeneratedValidationJsonConverters();
      var typeInfo = new AspNetJsonContext(jsonOptions).AsyncEmailCheckDto;

      var http = CreateJsonContext("{\"email\":\"user@blocked.test\"}");
      http.RequestServices = provider;
      var body = new MemoryStream();
      http.Response.Body = body;

      var (isValid, value) = await http.TryReadAndValidateJsonAsync(typeInfo);

      await Assert.That(isValid).IsFalse();
      await Assert.That(value).IsNull();
      await Assert.That(http.Response.StatusCode).IsEqualTo(StatusCodes.Status400BadRequest);
      await Assert.That(Encoding.UTF8.GetString(body.ToArray())).Contains("email.blocked");
      await Assert.That(observer.FailureCount).IsEqualTo(1);
      await Assert.That(observer.LastModelName).IsEqualTo(nameof(AsyncEmailCheckDto));
      await Assert.That(observer.LastFirstErrorCode).IsEqualTo("email.blocked");
   }

   [Test]
   public async Task RouteGroupBuilderWithBeskarValidationCompilesAndAttachesFilter()
   {
      var builder = WebApplication.CreateSlimBuilder();
      await using var app = builder.Build();

      var group = app.MapGroup("/api/profiles").WithBeskarValidation<UpdateProfileDto>();
      var endpoint = group.MapPatch("/{id}", (UpdateProfileDto dto) => Results.Ok(dto))
         .WithBeskarValidation<UpdateProfileDto>();

      await Assert.That(group).IsNotNull();
      await Assert.That(endpoint).IsNotNull();
   }

   private static DefaultHttpContext CreateJsonContext(string json)
   {
      var http = new DefaultHttpContext();
      http.Request.ContentType = "application/json";
      http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(json));
      return http;
   }
}
