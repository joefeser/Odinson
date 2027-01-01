using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Odinson.Tests.Generation;

// Types that the assembly lists, against System.Text.Json's own list of the same types.
public sealed class ListedTypeTests
{
    private static readonly Stop Here = new() { Name = "é\"", At = 1.5 };

    private delegate T? ReadWhole<T>(ReadOnlySpan<byte> json);

    [Fact]
    public void AGenericType()
    {
        Check(new Page<Stop> { Items = [Here, null!], Next = 7, First = Here, Note = "x" }, Page<Stop>.FromJson, static value => value.ToJson());
        Check(new Page<Stop>(), Page<Stop>.FromJson, static value => value.ToJson());
        Check(new Page<int> { Items = [1, -2], First = 5 }, Page<int>.FromJson, static value => value.ToJson());
        Check(new Page<Page<Stop>> { Items = [new() { First = Here }] }, Page<Page<Stop>>.FromJson, static value => value.ToJson());
        Check(new StopPage { Items = [Here], Next = 1, Total = long.MaxValue }, StopPage.FromJson, static value => value.ToJson());
    }

    [Fact]
    public void ARecordAndAStruct()
    {
        Check(new Entry<string, Stop>("k", Here) { IsNew = true, Day = new DateOnly(2027, 1, 1) }, Entry<string, Stop>.FromJson, static value => value.ToJson());
        Check(new Entry<long?, List<decimal>>(null, [1.50m]) { IsNew = false }, Entry<long?, List<decimal>>.FromJson, static value => value.ToJson());
        Check(new Both<Stop> { Left = Here }, Both<Stop>.FromJson, static value => value.ToJson());
        Check(new Shelf<int>.Box<string> { Number = 2, Names = new() { ["a"] = "b" } }, Shelf<int>.Box<string>.FromJson, static value => value.ToJson());
    }

    [Fact]
    public void ACollection()
    {
        Check([Here, null!], List<Stop>.FromJson, static value => value.ToJson());
        Check([1, 2, int.MinValue], List<int>.FromJson, static value => value.ToJson());
        Check([new Page<Stop> { First = Here }], IReadOnlyList<Page<Stop>>.FromJson, static value => value.ToJson());
        Check(["a", "ü"], HashSet<string>.FromJson, static value => value.ToJson());
        Check(new() { ["a"] = Here, ["b"] = null! }, Dictionary<string, Stop>.FromJson, static value => value.ToJson());
        Check(new Dictionary<int, List<Stop?>> { [3] = [null, Here] }, IReadOnlyDictionary<int, List<Stop?>>.FromJson, static value => value.ToJson());
    }

    [Fact]
    public void TheSettingsOfTheList()
    {
        var value = new Styled<DayOfWeek> { FirstValue = DayOfWeek.Friday, AllValues = [DayOfWeek.Monday] };
        const string Json = """{"firstValue":"Friday","allValues":["Monday"]}""";
        Assert.Equal(Json, value.ToJson());
        Assert.Equal(Json, Styled<DayOfWeek>.FromJson(Json)!.ToJson());
        Assert.Equal("""["Sunday"]""", List<DayOfWeek>.FromJson("""["Sunday"]""")!.ToJson());

        var root = new Branch<int> { Value = 1 };
        root.Parts = [new() { Parent = root, Value = 2 }];
        Assert.Equal("""{"Value":1,"Parts":[{"Value":2,"Parts":null,"Parent":null}],"Parent":null}""", root.ToJson());
    }

    // Both would be called ListOfStopJson or PageOfStopJson.
    [Fact]
    public void TypesWithTheSameNameKeepApart()
    {
        Assert.Equal("""[{"Zone":4}]""", List<Far.Stop>.FromJson("""[{"Zone":4}]""")!.ToJson());
        Assert.Equal("""[{"n":null,"At":4}]""", List<Stop>.FromJson("""[{"At":4}]""")!.ToJson());
        Assert.Equal("""{"Number":1}""", PageOfStop.FromJson("""{"Number":1}""")!.ToJson());
        Assert.Equal(1, Page<Stop>.FromJson("""{"Next":1}""")!.Next);
    }

    // A marked type keeps what it says about the elements, whatever the list says about the same collection.
    [Fact]
    public void AMember()
    {
        Judge.Everything(new Trip
        {
            Stops = new() { Items = [Here], First = Here },
            Numbers = [null, new() { Items = [1] }],
            Sides = new() { ["x"] = new() { Right = Here } },
            Maybe = new Both<Stop> { Left = Here },
            Texts = [1, 2],
        });
        Judge.Everything(new Trip());
    }

    [Fact]
    public void AConverterCallsItsMethods()
    {
        const string Json = """{"Pack":[{"Items":null,"Next":1,"First":null},null,{"Items":[{"n":"a","At":2}],"Next":3,"First":null}],"After":4}""";
        Assert.Equal(Json, Journey.FromJson(Json)!.ToJson());
        Assert.Equal(Json.Length, Journey.FromJson(Json.Replace(":", " : ", StringComparison.Ordinal).Replace(",", " , ", StringComparison.Ordinal))!.ToJsonUtf8Bytes().Length);

        // The converter stops at a wrong value, and the error says where it was.
        var error = Assert.Throws<JsonException>(static () => Journey.FromJson("""{"Pack":[{"Next":1},{"Next":tru}]}"""));
        Assert.Equal(("$.Pack[1].Next", 28), (error.Path, error.BytePositionInLine));
    }

    // The init-only setters of a generic base are found by their open form only.
    [Fact]
    public void AnInitOnlyMemberOfAGenericBase()
    {
        MarkedPage page = MarkedPage.FromJson("""{"Items":[{"Sku":"a","Quantity":2}],"Next":9,"First":{"Sku":"b","Quantity":1}}""")!;
        Assert.Equal((9, 1, "b"), (page.Next, page.Items!.Length, page.First!.Sku));
        Judge.Everything(new MarkedPage { Items = [new("a", 2)], Next = 5 });
    }

    [Fact]
    public async Task EveryWayInAndOut()
    {
        var value = new Page<Stop> { First = Here };
        byte[] json = value.ToJsonUtf8Bytes();
        string text = value.ToJson();
        Assert.Equal(text, Encoding.UTF8.GetString(json));
        string[] read =
        [
            Page<Stop>.FromJson(json)!.ToJson(), Page<Stop>.FromJson(json.AsMemory())!.ToJson(), Page<Stop>.FromJson(new ReadOnlySequence<byte>(json))!.ToJson(),
            Page<Stop>.FromJson(text)!.ToJson(), Page<Stop>.FromJson(new MemoryStream(json))!.ToJson(), (await Page<Stop>.FromJsonAsync(new MemoryStream(json)))!.ToJson(),
            (await Page<Stop>.FromJsonAsync(PipeReader.Create(new MemoryStream(json))))!.ToJson(),
        ];
        Assert.All(read, each => Assert.Equal(text, each));

        var buffer = new ArrayBufferWriter<byte>();
        value.WriteJson(buffer);
        Assert.Equal(json, buffer.WrittenSpan);
        var stream = new MemoryStream();
        value.WriteJson(stream);
        await value.WriteJsonAsync(stream);
        var pipe = PipeWriter.Create(stream);
        await value.WriteJsonAsync(pipe);
        Assert.Equal([.. json, .. json, .. json], stream.ToArray());
        byte[] exact = new byte[json.Length];
        Assert.True(value.TryWriteJson(exact, out int written));
        Assert.Equal((json.Length, false), (written, value.TryWriteJson(exact.AsSpan(1), out _)));

        Assert.True(Page<Stop>.TryFromJson(text, out Page<Stop>? tried) && Page<Stop>.TryFromJson(json, out tried));
        Assert.False(Page<Stop>.TryFromJson("""{"First":{"At":tru}}""", out tried, out JsonError error, out int position));
        Assert.Equal((null, JsonError.InvalidNumber, 15), (tried, error, position));
        Assert.False(Page<Stop>.TryFromJson("""{"First":{"At":tru}}"""u8, out tried, out error, out position));
        Assert.Equal((null, JsonError.InvalidNumber, 15), (tried, error, position));
    }

    [Fact]
    public async Task ManyValues()
    {
        Page<int>?[]? array = Page<int>.FromJsonArray("""[{"Next":1},null]"""u8);
        Assert.Equal([1, null], array!.Select(static page => page?.Next));
        Assert.Null(Page<int>.FromJsonArray("null"u8));

        var stream = new MemoryStream();
        await Page<int>.WriteJsonArrayAsync(stream, Pages());
        Assert.Equal("""[{"Items":null,"Next":1,"First":0},null]""", Encoding.UTF8.GetString(stream.ToArray()));
        stream.Position = 0;
        Assert.Equal([1, null], await Nexts(Page<int>.FromJsonArrayAsync(stream)));

        stream = new MemoryStream();
        await Page<int>.WriteJsonLinesAsync(stream, Pages());
        stream.Position = 0;
        Assert.Equal([1, null], await Nexts(Page<int>.FromJsonLinesAsync(stream)));

        static async IAsyncEnumerable<Page<int>?> Pages()
        {
            await Task.Yield();
            yield return new() { Next = 1 };
            yield return null;
        }

        static async Task<List<int?>> Nexts(IAsyncEnumerable<Page<int>?> pages)
        {
            var nexts = new List<int?>();
            await foreach (Page<int>? page in pages)
                nexts.Add(page?.Next);
            return nexts;
        }
    }

    [Fact]
    public async Task EitherTokenStopsTheValues()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (Page<int>? _ in Page<int>.FromJsonArrayAsync(new MemoryStream("[]"u8.ToArray()), source.Token))
            {
            }
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (Page<int>? _ in Page<int>.FromJsonArrayAsync(new MemoryStream("[]"u8.ToArray())).WithCancellation(source.Token))
            {
            }
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Page<int>.FromJsonAsync(new MemoryStream(), source.Token));
    }

    // A call on null is the caller's mistake, as for a type with [Json], and is reported before anything is written or awaited.
    [Fact]
    public void NullHasNoJson()
    {
        Page<Stop> none = null!;
        Assert.Throws<ArgumentNullException>(() => none.ToJson());
        Assert.Throws<ArgumentNullException>(() => none.ToJsonUtf8Bytes());
        Assert.Throws<ArgumentNullException>(() => none.WriteJson(new MemoryStream()));
        Assert.Throws<ArgumentNullException>(() => { _ = none.WriteJsonAsync(new MemoryStream()); });
        Assert.Throws<ArgumentNullException>(() => { _ = Page<Stop>.FromJsonAsync((Stream)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Page<Stop>.FromJsonArrayAsync(null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Page<Stop>.WriteJsonArrayAsync(new MemoryStream(), null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Page<Stop>.FromJson((string)null!); });
    }

    // What System.Text.Json writes and reads, also of documents that are cut off or damaged. It reads by reflection here: its
    // generated code sets every init-only member, also one that the document lacks and the type gives a value of its own.
    private static void Check<T>(T value, ReadWhole<T> read, Func<T, string> write)
    {
        var info = (JsonTypeInfo<T>)ListedContext.Default.GetTypeInfo(typeof(T))!;
        Assert.Equal(JsonSerializer.Serialize(value, info), write(value));

        byte[] json = JsonSerializer.SerializeToUtf8Bytes(value, info);
        Same(json);
        Same("null"u8.ToArray());
        for (int length = 0; length < json.Length; length++)
            Same(json[..length]);
        foreach (byte damage in "\"0x,}]\\n"u8)
        {
            for (int index = 0; index < json.Length; index++)
            {
                byte[] damaged = [.. json];
                damaged[index] = damage;
                Same(damaged);
            }
        }

        void Same(byte[] input)
        {
            string expected = Try(() => JsonSerializer.Serialize(JsonSerializer.Deserialize<T>(input)!, info));
            string actual = Try(() => read(input) is { } result ? JsonSerializer.Serialize(result, info) : "null");
            Assert.True(expected == actual, $"{Encoding.Latin1.GetString(input)}\nexpected {expected}\nactual   {actual}");
        }
    }

    private static string Try(Func<string> run)
    {
        try
        {
            return run();
        }
        catch (JsonException)
        {
            return "error";
        }
    }
}
