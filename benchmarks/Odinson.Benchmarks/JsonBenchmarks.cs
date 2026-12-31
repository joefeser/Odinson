using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace Odinson.Benchmarks;

/// <summary>Reads each document from UTF-8 bytes and writes it to a buffer that is used again.</summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class JsonBenchmarks
{
    private readonly byte[] _event = Documents.Event.ToJsonUtf8Bytes();
    private readonly byte[] _order = Documents.Order.ToJsonUtf8Bytes();
    private readonly byte[] _catalog = Documents.Catalog.ToJsonUtf8Bytes();
    private readonly ArrayBufferWriter<byte> _output = new(1 << 21);
    private Utf8JsonWriter _writer = null!;

    [GlobalSetup]
    public void Setup() => _writer = new Utf8JsonWriter(_output);

    [Benchmark(Baseline = true), BenchmarkCategory("Read event")]
    public Event? ReadEventSystemTextJson() => JsonSerializer.Deserialize(_event, DocumentContext.Default.Event);

    [Benchmark, BenchmarkCategory("Read event")]
    public Event? ReadEventOdinson() => Event.FromJson(_event);

    [Benchmark(Baseline = true), BenchmarkCategory("Read order")]
    public Order? ReadOrderSystemTextJson() => JsonSerializer.Deserialize(_order, DocumentContext.Default.Order);

    [Benchmark, BenchmarkCategory("Read order")]
    public Order? ReadOrderOdinson() => Order.FromJson(_order);

    [Benchmark(Baseline = true), BenchmarkCategory("Read catalog")]
    public Catalog? ReadCatalogSystemTextJson() => JsonSerializer.Deserialize(_catalog, DocumentContext.Default.Catalog);

    [Benchmark, BenchmarkCategory("Read catalog")]
    public Catalog? ReadCatalogOdinson() => Catalog.FromJson(_catalog);

    [Benchmark(Baseline = true), BenchmarkCategory("Write event")]
    public int WriteEventSystemTextJson() => Write(Documents.Event, DocumentContext.Default.Event);

    [Benchmark, BenchmarkCategory("Write event")]
    public int WriteEventOdinson()
    {
        _output.ResetWrittenCount();
        Documents.Event.WriteJson(_output);
        return _output.WrittenCount;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Write order")]
    public int WriteOrderSystemTextJson() => Write(Documents.Order, DocumentContext.Default.Order);

    [Benchmark, BenchmarkCategory("Write order")]
    public int WriteOrderOdinson()
    {
        _output.ResetWrittenCount();
        Documents.Order.WriteJson(_output);
        return _output.WrittenCount;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Write catalog")]
    public int WriteCatalogSystemTextJson() => Write(Documents.Catalog, DocumentContext.Default.Catalog);

    [Benchmark, BenchmarkCategory("Write catalog")]
    public int WriteCatalogOdinson()
    {
        _output.ResetWrittenCount();
        Documents.Catalog.WriteJson(_output);
        return _output.WrittenCount;
    }

    private int Write<T>(T value, JsonTypeInfo<T> type)
    {
        _output.ResetWrittenCount();
        _writer.Reset();
        JsonSerializer.Serialize(_writer, value, type);
        _writer.Flush();
        return _output.WrittenCount;
    }
}
