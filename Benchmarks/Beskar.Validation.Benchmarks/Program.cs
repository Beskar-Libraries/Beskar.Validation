using BenchmarkDotNet.Running;
using Beskar.Validation.Benchmarks;

BenchmarkRunner.Run<ValidationBenchmarks>(args: args);
