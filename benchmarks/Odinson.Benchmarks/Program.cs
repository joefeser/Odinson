using BenchmarkDotNet.Running;
using Odinson.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(JsonBenchmarks).Assembly).Run(args);
