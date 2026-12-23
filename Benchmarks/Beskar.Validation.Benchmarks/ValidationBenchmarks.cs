using System.Buffers;
using System.ComponentModel.DataAnnotations;
using BenchmarkDotNet.Attributes;
using Beskar.Memory.Results;
using Beskar.Pipelines;
using Beskar.Pipelines.Contracts.Interfaces;
using Beskar.Pipelines.Contracts.Models;
using Beskar.Pipelines.DependencyInjection;
using Beskar.Pipelines.Transports;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.DependencyInjection;
using Beskar.Validation.Engine;
using Beskar.Validation.Generated;
using Beskar.Validation.Pipelines.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using DataAnnotationsValidationContext = System.ComponentModel.DataAnnotations.ValidationContext;
using DataAnnotationsValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace Beskar.Validation.Benchmarks;

[MemoryDiagnoser]
[ShortRunJob]
public class ValidationBenchmarks
{
   private BenchFlatDto _validFlat = null!;
   private BenchFlatDto _invalidFlat = null!;
   private DataAnnotationsFlatDto _validDataAnnotations = null!;
   private DataAnnotationsFlatDto _invalidDataAnnotations = null!;
   private BenchOrderCommand _validOrder = null!;
   private BenchOrderCommand _invalidOrder = null!;
   private BenchPatchDto _validPatch = null!;
   private ArrayBufferWriter<byte> _jsonBuffer = null!;
   private ServiceProvider _provider = null!;
   private AsyncServiceScope _scope;
   private IPipelineDispatcher _dispatcher = null!;
   private InMemoryTransportContext _transport = null!;

   [GlobalSetup]
   public void Setup()
   {
      _validFlat = new BenchFlatDto("Din Djarin", "din@beskar.dev", 35, "DE");
      _invalidFlat = new BenchFlatDto("X", "bad-email", 10, "XX");

      _validDataAnnotations = new DataAnnotationsFlatDto
      {
         Name = "Din Djarin",
         Email = "din@beskar.dev",
         Age = 35,
         Country = "DE"
      };

      _invalidDataAnnotations = new DataAnnotationsFlatDto
      {
         Name = "X",
         Email = "bad-email",
         Age = 10,
         Country = "XX"
      };

      _validOrder = new BenchOrderCommand(
         new BenchOrderId(Guid.CreateVersion7()),
         "din@beskar.dev",
         BenchOrderStatus.Confirmed,
         new BenchAddress("100 Forge Way", "US", "90210"),
         [
            new BenchOrderLine("beskar-ingot", 2, 199.95m),
            new BenchOrderLine("jetpack-fuel", 1, 49.50m),
            new BenchOrderLine("whistling-birds", 3, 120.00m),
            new BenchOrderLine("vibro-blade", 1, 85.25m),
            new BenchOrderLine("pauldron-plate", 2, 310.00m)
         ]);

      _invalidOrder = _validOrder with { OrderId = BenchOrderId.Empty, Email = "bad" };

      _validPatch = new BenchPatchDto
      {
         DisplayName = Patch<string>.Of("Din Djarin"),
         BackupEmail = Patch<string?>.Null()
      };

      _jsonBuffer = new ArrayBufferWriter<byte>(1024);

      var services = new ServiceCollection();
      services.AddBeskarValidation().AddGeneratedValidators();
      services.AddBeskarPipelines().UseBeskarValidation().AddGeneratedPipelineHandlers();

      _provider = services.BuildServiceProvider();
      _scope = _provider.CreateAsyncScope();
      _dispatcher = _scope.ServiceProvider.GetRequiredService<IPipelineDispatcher>();
      _transport = new InMemoryTransportContext().WithMetadata("X-Correlation-Id", "bench-corr-001");
   }

   [GlobalCleanup]
   public void Cleanup()
   {
      _scope.Dispose();
      _provider.Dispose();
   }

   [Benchmark(Baseline = true)]
   public bool DataAnnotationsValidFlat()
   {
      var list = new List<DataAnnotationsValidationResult>(4);
      return Validator.TryValidateObject(_validDataAnnotations, new DataAnnotationsValidationContext(_validDataAnnotations), list, validateAllProperties: true);
   }

   [Benchmark]
   public bool BeskarValidFlatValidatePooled()
   {
      using var result = _validFlat.Validate();
      return result.IsValid;
   }

   [Benchmark]
   public bool BeskarValidFlatIsValid()
      => _validFlat.IsValid();

   [Benchmark]
   public Result<BenchFlatDto, ValidationFailure> BeskarValidFlatToResult()
      => _validFlat.ValidateToResult();

   [Benchmark]
   public bool BeskarValidDeepNestedOrder()
   {
      using var result = _validOrder.Validate();
      return result.IsValid;
   }

   [Benchmark]
   public bool BeskarValidPatchTriState()
   {
      using var result = _validPatch.Validate();
      return result.IsValid;
   }

   [Benchmark]
   public int DataAnnotationsInvalidFlat()
   {
      var list = new List<DataAnnotationsValidationResult>(4);
      Validator.TryValidateObject(_invalidDataAnnotations, new DataAnnotationsValidationContext(_invalidDataAnnotations), list, validateAllProperties: true);
      return list.Count;
   }

   [Benchmark]
   public int BeskarInvalidFlatPooledAndRfc7807Json()
   {
      _jsonBuffer.Clear();
      using var result = _invalidFlat.Validate();
      result.WriteProblemDetailsJson(_jsonBuffer);
      return _jsonBuffer.WrittenCount;
   }

   [Benchmark]
   public bool BeskarInvalidFlatIsValid()
      => _invalidFlat.IsValid();

   [Benchmark]
   public ValueTask<PipelineResult<int>> BeskarPipelinesValidOrder()
      => _dispatcher.SendAsync(_validOrder, _transport);

   [Benchmark]
   public ValueTask<PipelineResult<int>> BeskarPipelinesInvalidOrderShortCircuit()
      => _dispatcher.SendAsync(_invalidOrder, _transport);
}
