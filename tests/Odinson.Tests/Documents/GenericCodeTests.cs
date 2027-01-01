using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using Odinson.Tests.Generation;

namespace Odinson.Tests.Documents;

// Code that is generic over the types with [Json] has the methods of each.
public sealed class GenericCodeTests
{
    private const string Json = """{"Text":"a","Number":7}""";

    [Fact]
    public Task AClassIsReadAndWrittenFromEverywhere() => ReadAndWriteEverywhere<Dense>(Json);

    [Fact]
    public Task AStructIsReadAndWrittenFromEverywhere() => ReadAndWriteEverywhere<NullsLeftOutValue>("""{"Number":1,"Text":"a"}""");

    [Fact]
    public void NullIsNoStruct()
    {
        Assert.Null(Read<Dense>("null"));
        Assert.Throws<JsonException>(() => Read<NullsLeftOutValue>("null"));
        Assert.Throws<JsonException>(() => Read<Dense>("{"));
    }

    private static T? Read<T>(string json)
        where T : IJson<T> => JsonExtensions.FromJson<T>(json);

    private static async Task ReadAndWriteEverywhere<T>(string json)
        where T : IJson<T>
    {
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        T value = JsonExtensions.FromJson<T>(json)!;
        Assert.Equal(json, value.ToJson());
        Assert.Equal(bytes, value.ToJsonUtf8Bytes());
        Assert.Equal(json, JsonExtensions.FromJson<T>(bytes)!.ToJson());
        Assert.Equal(json, JsonExtensions.FromJson<T>(new ReadOnlySequence<byte>(bytes))!.ToJson());
        Assert.Equal(json, JsonExtensions.FromJson<T>(new MemoryStream(bytes))!.ToJson());
        Assert.Equal(json, (await JsonExtensions.FromJsonAsync<T>(new MemoryStream(bytes)))!.ToJson());
        Assert.Equal(json, (await JsonExtensions.FromJsonAsync<T>(PipeReader.Create(new MemoryStream(bytes))))!.ToJson());
        Assert.True(JsonExtensions.TryFromJson(bytes, out T? tried));
        Assert.Equal(json, tried!.ToJson());

        var output = new ArrayBufferWriter<byte>();
        value.WriteJson(output);
        Assert.Equal(bytes, output.WrittenSpan);
        var buffer = new byte[bytes.Length];
        Assert.True(value.TryWriteJson(buffer, out int written));
        Assert.Equal(bytes, buffer[..written]);
        Assert.False(value.TryWriteJson(new byte[bytes.Length - 1], out _));
        var stream = new MemoryStream();
        value.WriteJson(stream);
        await value.WriteJsonAsync(stream);
        PipeWriter pipe = PipeWriter.Create(stream, new StreamPipeWriterOptions(leaveOpen: true));
        await value.WriteJsonAsync(pipe);
        Assert.Equal(json + json + json, Encoding.UTF8.GetString(stream.ToArray()));
    }
}
