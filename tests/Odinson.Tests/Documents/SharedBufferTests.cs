using System.Buffers;
using System.Text;
using System.Text.Json.Serialization;
using Odinson.Documents;

namespace Odinson.Tests.Documents;

[Json]
public partial class Login
{
    public string? Password { get; set; }
    public string? Broken { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)]
    public double Number { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)]
    public string? Last => Fails ? throw new InvalidOperationException() : null;

    internal bool Fails { get; set; }
}

// What a document held must not be found by the next one who rents a buffer.
[Collection(nameof(SharedBufferTests))]
[CollectionDefinition(nameof(SharedBufferTests), DisableParallelization = true)]
public sealed class SharedBufferTests
{
    private const string Secret = "correct horse battery staple";

    [Theory]
    [InlineData(1)]
    [InlineData(200)]
    [InlineData(5000)]
    public void NothingIsLeftBehind(int repeats)
    {
        string password = Repeat(repeats);
        string json = "{\"Password\":\"" + password + "\\n\"}";
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        var login = new Login { Password = password };

        AssertClean(() => Login.FromJson(json));
        AssertClean(() => Login.FromJson(bytes));
        AssertClean(() => Login.FromJson(Split(bytes)));
        AssertClean(() => Login.FromJson(new MemoryStream(bytes)));
        AssertClean(() => login.ToJson());
        AssertClean(() => login.ToJsonUtf8Bytes());
        AssertClean(() => login.WriteJson(Stream.Null));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(200)]
    [InlineData(5000)]
    public void NothingIsLeftBehindByAnError(int repeats)
    {
        string password = Repeat(repeats);
        string cutOff = "{\"Password\":\"" + password + "\\n\",\"Broken\":";
        byte[] bytes = Encoding.UTF8.GetBytes(cutOff);
        byte[] halfPair = Encoding.UTF8.GetBytes("{\"Password\":\"" + password + "\\uD800\"}");

        AssertClean(() => Login.FromJson(cutOff));
        AssertClean(() => Login.FromJson(cutOff + '\uD800'));
        AssertClean(() => Login.FromJson(halfPair));
        AssertClean(() => Login.FromJson(Split(bytes)));
        AssertClean(() => Login.FromJson(new MemoryStream(bytes)));
        AssertClean(() => new Login { Password = password, Number = double.NaN }.ToJson());
        AssertClean(() => new Login { Password = password, Fails = true }.ToJson());
        AssertClean(() => new Login { Password = password, Fails = true }.WriteJson(Stream.Null));
    }

    [Fact]
    public void AnOutputIsClearedWithoutKnowingWhatWasWritten()
    {
        var output = new PooledOutput();
        Encoding.UTF8.GetBytes(Secret, output.GetMemory().Span);

        AssertClean(output.Dispose);
        output.Dispose();
    }

    // Without the runtime's string builders, which use the pool themselves and leave the text there.
    private static string Repeat(int count) => new StringBuilder(Secret.Length * count).Insert(0, Secret, count).ToString();

    private static void AssertClean(Action run)
    {
        try
        {
            run();
        }
        catch (Exception error) when (error is System.Text.Json.JsonException or ArgumentException or InvalidOperationException)
        {
        }

        for (int size = 16; size <= 1 << 20; size *= 2)
        {
            AssertNoneHolds("horse battery"u8, size);
            AssertNoneHolds("horse battery".AsSpan(), size);
        }
    }

    // Rents more buffers than one thread keeps for itself. Nothing here may use the pool otherwise, as LINQ does.
    private static void AssertNoneHolds<T>(ReadOnlySpan<T> secret, int size)
        where T : IEquatable<T>
    {
        var rented = new T[4][];
        for (int i = 0; i < rented.Length; i++)
        {
            rented[i] = ArrayPool<T>.Shared.Rent(size);
            Assert.True(rented[i].AsSpan().IndexOf(secret) < 0, $"A buffer of {rented[i].Length} {typeof(T).Name}s holds the secret.");
        }

        foreach (T[] buffer in rented)
            ArrayPool<T>.Shared.Return(buffer);
    }

    private static ReadOnlySequence<byte> Split(byte[] bytes)
    {
        var second = new Segment(bytes.AsMemory(bytes.Length / 2), null);
        var first = new Segment(bytes.AsMemory(0, bytes.Length / 2), second);
        return new ReadOnlySequence<byte>(first, 0, second, second.Memory.Length);
    }

    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        public Segment(ReadOnlyMemory<byte> memory, Segment? next)
        {
            Memory = memory;
            if (next is null)
                return;
            next.RunningIndex = memory.Length;
            Next = next;
        }
    }
}
