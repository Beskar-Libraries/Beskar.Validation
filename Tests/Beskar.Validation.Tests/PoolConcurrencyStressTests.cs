using System.Buffers;
using System.Text;
using System.Text.Json;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class PoolConcurrencyStressTests
{
   [Test]
   public async Task ParallelValidationAndRfc7807SerializationMaintainsPoolIntegrity()
   {
      const int workers = 16;
      const int iterations = 250;
      var tasks = new Task[workers];

      for (var w = 0; w < workers; w++)
      {
         var workerId = w;
         tasks[w] = Task.Run(() =>
         {
            for (var i = 0; i < iterations; i++)
            {
               if ((i & 1) == 0)
               {
                  var valid = new HardenedEdgeCaseModel { Tier = 2m, Bucket = 10L, Level = 1 };
                  using var ok = valid.Validate();

                  if (!ok.IsValid)
                  {
                     throw new InvalidOperationException("Valid model unexpectedly failed.");
                  }
               }
               else
               {
                  var invalid = new HardenedEdgeCaseModel
                  {
                     Score = double.NaN,
                     Tier = 99m,
                     RequiredPatchName = Patch<string>.Null()
                  };

                  using var result = invalid.Validate();

                  if (result.Count != 3)
                  {
                     throw new InvalidOperationException($"Expected 3 errors on worker {workerId}, got {result.Count}.");
                  }

                  var writer = new ArrayBufferWriter<byte>(512);
                  result.WriteProblemDetailsJson(writer);
                  var json = Encoding.UTF8.GetString(writer.WrittenSpan);
                  using var doc = JsonDocument.Parse(json);

                  if (doc.RootElement.GetProperty("violations").GetArrayLength() != 3)
                  {
                     throw new InvalidOperationException("Unexpected RFC 9457 violation count.");
                  }

                  result.Dispose();
               }
            }
         });
      }

      await Task.WhenAll(tasks);
   }

   [Test]
   public async Task PooledValidationResultStaleVersionGuardRejectsUseAfterDispose()
   {
      var invalid = new FailFastModel("", "", "");
      var copyA = invalid.Validate();
      var copyB = copyA;

      copyA.Dispose();

      using var fresh = invalid.Validate();
      await Assert.That(fresh.IsInvalid).IsTrue();

      var threw = false;

      try
      {
         _ = copyB.Count;
      }
      catch (ObjectDisposedException)
      {
         threw = true;
      }

      await Assert.That(threw).IsTrue();
   }
}
