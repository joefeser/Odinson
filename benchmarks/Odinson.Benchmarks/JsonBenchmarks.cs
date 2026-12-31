using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;

namespace Odinson.Benchmarks;

/// <summary>Times and allocations as Native AOT, where nothing depends on how far the JIT has come.</summary>
[SimpleJob(RuntimeMoniker.NativeAot10_0)]
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class JsonBenchmarks
{
    private readonly Operations _operations = new();

    [Benchmark(Baseline = true), BenchmarkCategory("Read event")]
    public Event? ReadEventSystemTextJson() => _operations.ReadEventSystemTextJson();

    [Benchmark, BenchmarkCategory("Read event")]
    public Event? ReadEventOdinson() => _operations.ReadEventOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Read order")]
    public Order? ReadOrderSystemTextJson() => _operations.ReadOrderSystemTextJson();

    [Benchmark, BenchmarkCategory("Read order")]
    public Order? ReadOrderOdinson() => _operations.ReadOrderOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Read catalog")]
    public Catalog? ReadCatalogSystemTextJson() => _operations.ReadCatalogSystemTextJson();

    [Benchmark, BenchmarkCategory("Read catalog")]
    public Catalog? ReadCatalogOdinson() => _operations.ReadCatalogOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Write event")]
    public int WriteEventSystemTextJson() => _operations.WriteEventSystemTextJson();

    [Benchmark, BenchmarkCategory("Write event")]
    public int WriteEventOdinson() => _operations.WriteEventOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Write order")]
    public int WriteOrderSystemTextJson() => _operations.WriteOrderSystemTextJson();

    [Benchmark, BenchmarkCategory("Write order")]
    public int WriteOrderOdinson() => _operations.WriteOrderOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Write catalog")]
    public int WriteCatalogSystemTextJson() => _operations.WriteCatalogSystemTextJson();

    [Benchmark, BenchmarkCategory("Write catalog")]
    public int WriteCatalogOdinson() => _operations.WriteCatalogOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Read account")]
    public Account? ReadAccountSystemTextJson() => _operations.ReadAccountSystemTextJson();

    [Benchmark, BenchmarkCategory("Read account")]
    public Account? ReadAccountOdinson() => _operations.ReadAccountOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Read account in another order")]
    public Account? ReadAccountInOtherOrderSystemTextJson() => _operations.ReadAccountInOtherOrderSystemTextJson();

    [Benchmark, BenchmarkCategory("Read account in another order")]
    public Account? ReadAccountInOtherOrderOdinson() => _operations.ReadAccountInOtherOrderOdinson();

    [Benchmark(Baseline = true), BenchmarkCategory("Write account")]
    public int WriteAccountSystemTextJson() => _operations.WriteAccountSystemTextJson();

    [Benchmark, BenchmarkCategory("Write account")]
    public int WriteAccountOdinson() => _operations.WriteAccountOdinson();
}
