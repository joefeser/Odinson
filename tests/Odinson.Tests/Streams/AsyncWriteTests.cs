using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace Odinson.Tests.Streams;

public sealed class AsyncWriteTests
{
    private static readonly Row s_row = new(1, "é \"x\"", [1, 2]);

    [Fact]
    public async Task ADocument()
    {
        var stream = new RecordingStream();
        await s_row.WriteJsonAsync(stream);
        Assert.Equal(s_row.ToJson(), stream.Text);

        var pipe = new Pipe();
        await s_row.WriteJsonAsync(pipe.Writer);
        Assert.True(pipe.Reader.TryRead(out ReadResult written));
        Assert.Equal(s_row.ToJson(), Encoding.UTF8.GetString(written.Buffer));
        Assert.False(written.IsCompleted);
    }

    [Fact]
    public async Task CancellationStopsWriting()
    {
        var canceled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await s_row.WriteJsonAsync(new RecordingStream(), canceled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await s_row.WriteJsonAsync(new Pipe().Writer, canceled));

        // Nobody reads, so the flush waits until it is told to stop.
        var pipe = new Pipe(new PipeOptions(pauseWriterThreshold: 1, resumeWriterThreshold: 1));
        ValueTask write = s_row.WriteJsonAsync(pipe.Writer);
        Assert.False(write.IsCompleted);
        pipe.Writer.CancelPendingFlush();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await write);
    }

    [Fact]
    public void NothingToWriteToIsAnErrorAtOnce()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = s_row.WriteJsonAsync((Stream)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = s_row.WriteJsonAsync((PipeWriter)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Row.WriteJsonArrayAsync(null!, Rows(0)); });
        Assert.Throws<ArgumentNullException>(() => { _ = Row.WriteJsonLinesAsync(new MemoryStream(), null!); });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3000)]
    public async Task Elements(int count)
    {
        var expected = new List<Row?>();
        await foreach (Row? row in Rows(count))
            expected.Add(row);

        var array = new RecordingStream();
        await Row.WriteJsonArrayAsync(array, Rows(count));
        Assert.Equal(JsonSerializer.Serialize(expected), array.Text);

        var lines = new RecordingStream();
        await Row.WriteJsonLinesAsync(lines, Rows(count));
        Assert.Equal(string.Concat(expected.Select(row => JsonSerializer.Serialize(row) + "\n")), lines.Text);

        // Together, not one by one: a row has about ten bytes.
        Assert.InRange(array.Writes, 1, 1 + count / 500);
    }

    [Fact]
    public async Task WhatIsWrittenGoesOutBeforeAWait()
    {
        var rows = Channel.CreateUnbounded<Row?>();
        var stream = new RecordingStream();
        await rows.Writer.WriteAsync(new Row(1));
        await rows.Writer.WriteAsync(null);
        Task write = Row.WriteJsonLinesAsync(stream, rows.Reader.ReadAllAsync()).AsTask();
        Assert.True(await stream.Flushed.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.Equal("{\"A\":1,\"B\":null,\"C\":null}\nnull\n|", stream.Text);
        rows.Writer.Complete();
        await write;
        Assert.Equal("{\"A\":1,\"B\":null,\"C\":null}\nnull\n|", stream.Text);
    }

    [Fact]
    public async Task AFailedWriteStopsTheValues()
    {
        bool isDisposed = false;
        await Assert.ThrowsAsync<IOException>(async () => await Row.WriteJsonArrayAsync(new RecordingStream(failAtWrite: 1), Endless()).AsTask().WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.True(isDisposed);

        async IAsyncEnumerable<Row?> Endless([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            try
            {
                yield return new Row(1);
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                isDisposed = true;
            }
        }
    }

    [Fact]
    public async Task AnErrorOfTheValuesComesThrough()
    {
        var stream = new RecordingStream();
        await Assert.ThrowsAsync<InvalidDataException>(async () => await Row.WriteJsonArrayAsync(stream, Failing()));

        static async IAsyncEnumerable<Row?> Failing()
        {
            yield return new Row(1);
            await Task.Yield();
            throw new InvalidDataException();
        }
    }

    [Fact]
    public async Task CancellationReachesTheValues()
    {
        using var source = new CancellationTokenSource();
        var rows = Channel.CreateUnbounded<Row?>();
        Task write = Row.WriteJsonArrayAsync(new RecordingStream(), rows.Reader.ReadAllAsync(), source.Token).AsTask();
        await source.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await write.WaitAsync(TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public async Task WhatIsWrittenCanBeReadAgain()
    {
        var stream = new MemoryStream();
        await Row.WriteJsonArrayAsync(stream, Rows(5000));
        int count = 0;
        await using IAsyncEnumerator<Row?> expected = Rows(5000).GetAsyncEnumerator();
        await foreach (Row? row in Row.FromJsonArrayAsync(new PieceStream(stream.ToArray(), 1000)))
        {
            Assert.True(await expected.MoveNextAsync());
            Assert.Equal(expected.Current?.A, row?.A);
            count++;
        }

        Assert.Equal(5000, count);
    }

    private static async IAsyncEnumerable<Row?> Rows(int count)
    {
        for (int i = 0; i < count; i++)
            yield return i % 3 == 1 ? null : new Row(i);
        await Task.CompletedTask;
    }
}
