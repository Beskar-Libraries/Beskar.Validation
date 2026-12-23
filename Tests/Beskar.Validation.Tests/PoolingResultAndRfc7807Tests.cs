using System.Buffers;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class PoolingResultAndRfc7807Tests
{
   [Test]
   public async Task PooledResultDoubleDisposeIsSafeAndAccessAfterDisposeThrows()
   {
      var invalid = new AddressModel("X", "XX", "!");
      var result = invalid.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(result.Count).IsEqualTo(4);

      result.Dispose();
      result.Dispose();

      var threw = false;

      try
      {
         _ = result.Count;
      }
      catch (ObjectDisposedException)
      {
         threw = true;
      }

      await Assert.That(threw).IsTrue();
   }

   [Test]
   public async Task ValidPooledResultDisposeIsIdempotentNoOp()
   {
      var valid = new AddressModel("123 Main St", "US", "90210");
      var result = valid.Validate();

      await Assert.That(result.IsValid).IsTrue();
      result.Dispose();
      result.Dispose();
      await Assert.That(result.IsValid).IsTrue();
   }

   [Test]
   public async Task StreamingRfc7807JsonMatchesProblemDetailsModel()
   {
      var invalid = new AddressModel("X", "XX", "!");

      using var result = invalid.Validate();
      var problemOptions = new ValidationProblemOptions
      {
         Status = 422,
         Title = "Validation failed",
         Instance = "/api/addresses",
         TraceId = "trace-123",
         IncludeViolations = true
      };

      var model = result.ToProblemDetails(in problemOptions);

      await Assert.That(model.Status).IsEqualTo(422);
      await Assert.That(model.Instance).IsEqualTo("/api/addresses");
      await Assert.That(model.TraceId).IsEqualTo("trace-123");
      await Assert.That(model.Errors.Count).IsEqualTo(3);
      await Assert.That(model.Errors["PostalCode"].Length).IsEqualTo(2);
      await Assert.That(model.Violations!.Length).IsEqualTo(4);

      var buffer = new ArrayBufferWriter<byte>(512);
      result.WriteProblemDetailsJson(buffer, in problemOptions);

      var json = Encoding.UTF8.GetString(buffer.WrittenSpan);
      using var doc = JsonDocument.Parse(json);

      await Assert.That(doc.RootElement.GetProperty("status").GetInt32()).IsEqualTo(422);
      await Assert.That(doc.RootElement.GetProperty("title").GetString()).IsEqualTo("Validation failed");
      await Assert.That(doc.RootElement.GetProperty("instance").GetString()).IsEqualTo("/api/addresses");
      await Assert.That(doc.RootElement.GetProperty("traceId").GetString()).IsEqualTo("trace-123");
      await Assert.That(doc.RootElement.GetProperty("errors").GetProperty("Street").GetArrayLength()).IsEqualTo(1);
      await Assert.That(doc.RootElement.GetProperty("errors").GetProperty("PostalCode").GetArrayLength()).IsEqualTo(2);
      await Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength()).IsEqualTo(4);
   }
}
