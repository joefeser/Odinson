using System.IO.Pipelines;
using System.Text;
using System.Text.Json;

namespace Odinson.Tests.Streams;

public sealed class AsyncReadTests
{
    private static readonly string[] s_documents =
    [
        """{"A":1,"B":"text with \"quotes\" and \\ and { ] ,","C":[1,2,3]}""", "null", "", " ", """{"A":1} """, """{"A":1}x""", """{"A":""", "[]", "\uFEFF{\"A\":2}", "\uFEFF", "\uFEFFnull",
    ];

    public static TheoryData<int, bool> Pieces => new() { { 1, false }, { 1, true }, { 2, true }, { 3, false }, { 7, true }, { 5000, false }, { 5000, true } };

    [Theory]
    [MemberData(nameof(Pieces))]
    public async Task ADocumentFromAStream(int size, bool waits)
    {
        foreach (string document in s_documents)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(document);
            string expected = await Outcome(() => JsonSerializer.DeserializeAsync<Row>(new MemoryStream(bytes)));
            Assert.Equal(expected, await Outcome(() => Row.FromJsonAsync(new PieceStream(bytes, size, waits))));
            Assert.Equal(expected, await Outcome(() => new(Row.FromJson(new PieceStream(bytes, size)))));
            Assert.Equal(expected, await Outcome(() => Row.FromJsonAsync(PipeReader.Create(new PieceStream(bytes, size, waits)))));
        }
    }

    [Fact]
    public async Task ALongDocument()
    {
        var row = new Row(1, new string('é', 100_000), [.. Enumerable.Range(0, 20_000)]);
        byte[] bytes = row.ToJsonUtf8Bytes();
        foreach (int size in (int[])[1, 4096, 4097, int.MaxValue])
        {
            Row? read = await Row.FromJsonAsync(new PieceStream(bytes, size));
            Assert.Equal(row.B, read!.B);
            Assert.Equal(row.C, read.C);
        }
    }

    [Fact]
    public async Task AStructIsNotNull()
    {
        Assert.Equal(new Cell(3), await Cell.FromJsonAsync(new MemoryStream("{\"A\":3}"u8.ToArray())));
        await Assert.ThrowsAsync<JsonException>(async () => await Cell.FromJsonAsync(new MemoryStream("null"u8.ToArray())));
    }

    [Fact]
    public async Task CancellationStopsReading()
    {
        var canceled = new CancellationToken(canceled: true);
        byte[] json = "{\"A\":1}"u8.ToArray();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Row.FromJsonAsync(new PieceStream(json, 2), canceled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Row.FromJsonAsync(PipeReader.Create(new PieceStream(json, 2)), canceled));

        var pipe = new Pipe();
        ValueTask<Row?> read = Row.FromJsonAsync(pipe.Reader);
        pipe.Reader.CancelPendingRead();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await read.AsTask().WaitAsync(TimeSpan.FromSeconds(30)));

        await pipe.Writer.WriteAsync(json);
        await pipe.Writer.CompleteAsync();
        Assert.Equal(1, (await Row.FromJsonAsync(pipe.Reader))!.A);
    }

    [Fact]
    public async Task APipeIsReadToItsEndAndStaysOpen()
    {
        // Far more than a pipe lets its writer write before somebody reads.
        byte[] json = new Row(1, new string('x', 1_000_000)).ToJsonUtf8Bytes();
        var pipe = new Pipe();
        ValueTask<Row?> read = Row.FromJsonAsync(pipe.Reader);
        foreach (byte[] piece in json.Chunk(10_000))
            await pipe.Writer.WriteAsync(piece);
        await pipe.Writer.CompleteAsync();
        Assert.Equal(1_000_000, (await read)!.B!.Length);
        Assert.True(pipe.Reader.TryRead(out ReadResult rest) && rest.IsCompleted && rest.Buffer.IsEmpty);
    }

    [Fact]
    public void NothingToReadFromIsAnErrorAtOnce()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = Row.FromJsonAsync((Stream)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Row.FromJsonAsync((PipeReader)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Row.FromJsonArrayAsync(null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Row.FromJsonLinesAsync(null!); });
    }

#if !DEBUG
    // The C# compiler makes a class of every async method in a debug build.
    [Fact]
    public void AReadThatIsCompleteAtOnceAllocatesNothing()
    {
        var stream = new MemoryStream("{\"A\":3}"u8.ToArray());
        Run();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++)
            Run();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        void Run()
        {
            stream.Position = 0;
            ValueTask<Cell> read = Cell.FromJsonAsync(stream);
            Assert.True(read.IsCompletedSuccessfully);
            Assert.True(read.Result.A == 3);
        }
    }
#endif

    private static async Task<string> Outcome(Func<ValueTask<Row?>> read)
    {
        try
        {
            return JsonSerializer.Serialize(await read());
        }
        catch (JsonException)
        {
            return "error";
        }
    }
}
