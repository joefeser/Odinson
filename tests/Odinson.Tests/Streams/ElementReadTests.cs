using System.Text;
using System.Text.Json;

namespace Odinson.Tests.Streams;

public sealed class ElementReadTests
{
    private static readonly string[] s_documents =
    [
        "[]", " [ ] ", "null", " null ", "nul", "nullx", "null null", "", "  ", "[", "[null]", "[null,null]", "[,]", "[1]", "[{}]x", "[{\"A\":1}]", "[{\"A\":1},]", "[{\"A\":1} {\"A\":2}]", "[{\"A\":1}}",
        "[{\"A\":1},null , {\"A\":2,\"B\":\"]}\\\"\\\\\",\"C\":[1,[2]]}]", "[{\"A\":1},{\"B\":\"\\u0041\\\\\"}, {\"C\":[1,2]} ]", "[{\"B\":\"\\\"}\"},{\"A\":4}]", "[\"x\"]", "[{\"A\":1},\"x\"]", "[[{\"A\":1}]]", "[{\"A\":1]]",
        "{\"A\":1}", "{\"A\":1}\n{\"A\":2}\n", "{\"A\":1}\r\n\r\nnull\t{\"A\":2}", "{\"A\":1}{\"A\":2}", "{\"A\":1},{\"A\":2}", "{\"A\":1}\n{\"A\"", "null\nnull", "1\n2", "\uFEFF{\"A\":1}", "\uFEFF[{\"A\":1}]", "[{\"A\":1}]\n[]",
    ];

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(5, false)]
    [InlineData(1000, true)]
    public async Task EveryDocumentCutOffAnywhere(int size, bool waits)
    {
        foreach (string document in s_documents)
        {
            byte[] whole = Encoding.UTF8.GetBytes(document);
            for (int length = whole.Length; length >= 0; length--)
            {
                byte[] bytes = whole[..length];
                foreach (bool lines in (bool[])[false, true])
                {
                    string expected = await Outcome(JsonSerializer.DeserializeAsyncEnumerable<Row>(new MemoryStream(bytes), topLevelValues: lines));
                    var stream = new PieceStream(bytes, size, waits);
                    string actual = await Outcome(lines ? Row.FromJsonLinesAsync(stream) : Row.FromJsonArrayAsync(stream));
                    Assert.True(expected == actual, $"{Encoding.UTF8.GetString(bytes)}\nlines    {lines}\nexpected {expected}\nactual   {actual}");
                }
            }
        }
    }

    // System.Text.Json takes this for two values.
    [Fact]
    public async Task WordsNeedSpaceBetweenThem() =>
        Assert.Equal("error", await Outcome(Row.FromJsonLinesAsync(new MemoryStream("nullnull"u8.ToArray()))));

    [Fact]
    public void AWholeArray()
    {
        foreach (string document in s_documents)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(document);
            string expected = Try(() => JsonSerializer.Deserialize<Row?[]>(bytes));
            Assert.Equal(expected, Try(() => Row.FromJsonArray(bytes)));
        }

        Assert.Equal([new Cell(1), new Cell(2)], Cell.FromJsonArray("[{\"A\":1},{\"A\":2}]"u8)!);
        Assert.Throws<JsonException>(() => Cell.FromJsonArray("[null]"u8));

        static string Try(Func<Row?[]?> read)
        {
            try
            {
                return JsonSerializer.Serialize(read());
            }
            catch (JsonException)
            {
                return "error";
            }
        }
    }

    // The stream has no end, so waiting for one byte too many would never stop.
    [Fact]
    public async Task AnElementComesAsSoonAsItIsWhole()
    {
        var pipe = new System.IO.Pipelines.Pipe();
        await using IAsyncEnumerator<Row?> rows = Row.FromJsonArrayAsync(pipe.Reader.AsStream()).GetAsyncEnumerator();
        await pipe.Writer.WriteAsync("[{\"A\":1}"u8.ToArray());
        Assert.True(await rows.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.Equal(1, rows.Current!.A);
        ValueTask<bool> second = rows.MoveNextAsync();
        await pipe.Writer.WriteAsync(",{\"A\":"u8.ToArray());
        Assert.False(second.IsCompleted);
        await pipe.Writer.WriteAsync("2}"u8.ToArray());
        Assert.True(await second.AsTask().WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.Equal(2, rows.Current!.A);
        await pipe.Writer.CompleteAsync();
    }

    [Fact]
    public async Task ErrorsNameTheirPlaceInTheWholeStream()
    {
        JsonException array = await Assert.ThrowsAsync<JsonException>(async () => await Drain(Row.FromJsonArrayAsync(new PieceStream("[\n{\"A\":1},\n  {\"A\":2, \"C\":[1,\"x\"]}]"u8.ToArray(), 3))));
        Assert.Equal(("$[1].C[1]", 2, 17), (array.Path, array.LineNumber, array.BytePositionInLine));
        JsonException sameLine = await Assert.ThrowsAsync<JsonException>(async () => await Drain(Row.FromJsonArrayAsync(new PieceStream("[{\"A\":1},{\"A\":x}]"u8.ToArray(), 3))));
        Assert.Equal(("$[1].A", 0, 14), (sameLine.Path, sameLine.LineNumber, sameLine.BytePositionInLine));
        JsonException lines = await Assert.ThrowsAsync<JsonException>(async () => await Drain(Row.FromJsonLinesAsync(new PieceStream("{\"A\":1}\n{\"A\":x}"u8.ToArray(), 3))));
        Assert.Equal(("$.A", 1, 5), (lines.Path, lines.LineNumber, lines.BytePositionInLine));
    }

    // An array around the values counts, as in System.Text.Json.
    [Theory]
    [InlineData(62)]
    [InlineData(63)]
    [InlineData(64)]
    [InlineData(65)]
    [InlineData(5000)]
    public async Task Depth(int depth)
    {
        string value = $"{{\"Unknown\":{new string('[', depth - 1)}{new string(']', depth - 1)}}}";
        foreach (bool lines in (bool[])[false, true])
        {
            byte[] bytes = Encoding.UTF8.GetBytes(lines ? value : $"[{value}]");
            string expected = await Outcome(JsonSerializer.DeserializeAsyncEnumerable<Row>(new MemoryStream(bytes), topLevelValues: lines));
            Assert.Equal(expected, await Outcome(lines ? Row.FromJsonLinesAsync(new MemoryStream(bytes)) : Row.FromJsonArrayAsync(new MemoryStream(bytes))));
        }
    }

    [Fact]
    public async Task ALongElementInSmallPieces()
    {
        string text = new('x', 2_000_000);
        byte[] json = Encoding.UTF8.GetBytes($"[{{\"A\":1}},{{\"B\":\"{text}\"}},{{\"A\":3}}]");
        int count = 0;
        await foreach (Row? row in Row.FromJsonArrayAsync(new PieceStream(json, 1)))
            Assert.Equal(++count == 2 ? text : null, row!.B);
        Assert.Equal(3, count);
    }

#if !DEBUG
    // The C# compiler makes classes of async methods in a debug build.
    // Twenty megabytes, of which only one element and what a read brings are in memory.
    [Fact]
    public async Task ALongStreamNeedsLittleMemory()
    {
        byte[] json = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("{\"A\":123456}\n", 1_500_000)));
        var stream = new MemoryStream(json);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Task<int> count = CountAsync();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(count.IsCompletedSuccessfully);
        Assert.Equal(1_500_000, await count);
        Assert.InRange(allocated, 0, 100_000);

        async Task<int> CountAsync()
        {
            int cells = 0;
            await foreach (Cell _ in Cell.FromJsonLinesAsync(stream))
                cells++;
            return cells;
        }
    }
#endif

    [Fact]
    public async Task CancellationStopsBetweenPieces()
    {
        using var source = new CancellationTokenSource();
        var read = new List<int>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (Row? row in Row.FromJsonLinesAsync(new PieceStream("{\"A\":1}\n{\"A\":2}\n{\"A\":3}"u8.ToArray(), 8)).WithCancellation(source.Token))
            {
                read.Add(row!.A);
                await source.CancelAsync();
            }
        });
        Assert.Equal([1], read);
    }

    private static async Task Drain(IAsyncEnumerable<Row?> rows)
    {
        await foreach (Row? _ in rows)
        {
        }
    }

    // System.Text.Json reads ahead and may find an error before it gives the elements in front of it, so only whether
    // there is an error counts then.
    private static async Task<string> Outcome(IAsyncEnumerable<Row?> rows)
    {
        var result = new List<Row?>();
        try
        {
            await foreach (Row? row in rows)
                result.Add(row);
        }
        catch (JsonException)
        {
            return "error";
        }

        return JsonSerializer.Serialize(result);
    }
}
