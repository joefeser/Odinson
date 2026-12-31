using Odinson.Documents;
using Odinson.Tests.Documents;

namespace Odinson.Tests.Streams;

[Json]
public sealed partial class Branch
{
    public string? Name { get; set; }

    public List<Branch>? Branches { get; set; }

    public double Number { get; set; }
}

// Documents that are sent in parts. The observer needs the pool for itself, so nothing runs beside them.
[Collection(nameof(SharedBufferTests))]
public sealed class SynchronousWriteTests
{
    private static readonly Branch s_large = new()
    {
        Name = "root \"é\"",
        Branches = [.. Enumerable.Range(0, 2000).Select(static i => new Branch { Name = new string('b', i % 100), Number = i, Branches = i % 3 == 0 ? [new Branch(), null!] : null })],
    };

    [Fact]
    public void ALargeDocumentIsSentWhileItIsWritten()
    {
        byte[] expected = s_large.ToJsonUtf8Bytes();
        var stream = new CountingStream();
        s_large.WriteJson(stream);
        Assert.Equal(expected, stream.ToArray());
        Assert.InRange(stream.Largest, StreamOutput.UsualPartSize / 2, StreamOutput.UsualPartSize);
    }

    [Fact]
    public void ASmallDocumentIsSentAtOnceOrNotAtAll()
    {
        var stream = new CountingStream();
        new Branch { Name = new string('x', 10_000) }.WriteJson(stream);
        Assert.Equal(1, stream.Writes);
        Assert.Throws<ArgumentException>(() => new Branch { Name = new string('x', 10_000), Number = double.NaN }.WriteJson(stream));
        Assert.Equal(1, stream.Writes);
    }

    // One text that is longer than a part.
    [Fact]
    public void ALongTextIsSent()
    {
        var text = new Branch { Name = new string('é', 100_000) };
        var stream = new CountingStream();
        text.WriteJson(stream);
        Assert.Equal(text.ToJsonUtf8Bytes(), stream.ToArray());
    }

    [Fact]
    public void PiecesOfAnySizeAreSent()
    {
        byte[] expected = s_large.ToJsonUtf8Bytes();
        for (int size = 1; size < 500; size += 31)
        {
            var stream = new CountingStream();
            using var output = new StreamOutput(stream, partSize: 100);
            foreach (byte[] piece in expected.Chunk(size))
            {
                piece.CopyTo(output.GetMemory(piece.Length));
                output.Advance(piece.Length);
            }

            Assert.InRange(stream.Length, expected.Length - 1024, expected.Length - 1);
            output.SendRest();
            Assert.Equal(expected, stream.ToArray());
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    public void EveryBufferGoesBackOnce(int failAtWrite)
    {
        using var observer = new PoolObserver();
        Assert.Throws<IOException>(() => s_large.WriteJson(new CountingStream(failAtWrite)));
        observer.AssertAllWentBackOnce();
    }

    private sealed class CountingStream(int failAt = 0) : MemoryStream
    {
        public int Writes { get; private set; }

        public int Largest { get; private set; }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (++Writes == failAt)
                throw new IOException("The other end is gone.");
            Largest = Math.Max(Largest, buffer.Length);
            Write(buffer.ToArray(), 0, buffer.Length);
        }
    }
}
