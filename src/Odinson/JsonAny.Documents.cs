using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using Odinson.Documents;

namespace Odinson;

// The methods that the generator gives every type with [Json], and the ones that make a value.
public readonly partial struct JsonAny
{
    /// <summary>Reads one value, null too. After an error the result means nothing.</summary>
    public static JsonAny ReadJson(ref JsonReader reader) => new(reader.ReadRaw().ToArray());

    /// <summary>Writes the value without white space.</summary>
    public void WriteJson(ref JsonWriter writer) => JsonCopy.Write(_json.Span, ref writer);

    /// <summary>Reads a value from JSON as UTF-8 bytes.</summary>
    [OverloadResolutionPriority(1)]
    public static JsonAny FromJson(ReadOnlySpan<byte> utf8Json) => JsonSource.Read<JsonAny>(utf8Json);

    /// <summary>Reads a value from JSON as UTF-8 bytes.</summary>
    public static JsonAny FromJson(ReadOnlyMemory<byte> utf8Json) => JsonSource.Read<JsonAny>(utf8Json.Span);

    /// <summary>Reads a value from JSON as UTF-8 bytes in segments.</summary>
    public static JsonAny FromJson(in ReadOnlySequence<byte> utf8Json) => JsonSource.Read<JsonAny>(in utf8Json);

    /// <summary>Reads a value from JSON text.</summary>
    public static JsonAny FromJson(string json) => JsonSource.Read<JsonAny>(json);

    /// <summary>Reads a value from a stream of JSON, to the stream's end.</summary>
    public static JsonAny FromJson(Stream utf8Json) => JsonSource.Read<JsonAny>(utf8Json);

    /// <summary>Reads a value from a stream of JSON, to the stream's end.</summary>
    public static ValueTask<JsonAny> FromJsonAsync(Stream utf8Json, CancellationToken cancellationToken = default)
        => JsonSource.ReadAsync<JsonAny>(utf8Json, cancellationToken);

    /// <summary>Reads a value from a pipe of JSON, to the pipe's end.</summary>
    public static ValueTask<JsonAny> FromJsonAsync(PipeReader utf8Json, CancellationToken cancellationToken = default)
        => JsonSource.ReadAsync<JsonAny>(utf8Json, cancellationToken);

    /// <summary>Reads an array of values from JSON as UTF-8 bytes.</summary>
    public static JsonAny[]? FromJsonArray(ReadOnlySpan<byte> utf8Json) => JsonElements.ReadArray<JsonAny>(utf8Json);

    /// <summary>Reads a stream with an array of values, one value at a time.</summary>
    public static IAsyncEnumerable<JsonAny> FromJsonArrayAsync(Stream utf8Json, CancellationToken cancellationToken = default)
        => JsonElements.ReadArrayAsync<JsonAny>(utf8Json, cancellationToken);

    /// <summary>Reads a stream of JSON lines, one value at a time.</summary>
    public static IAsyncEnumerable<JsonAny> FromJsonLinesAsync(Stream utf8Json, CancellationToken cancellationToken = default)
        => JsonElements.ReadLinesAsync<JsonAny>(utf8Json, cancellationToken);

    /// <summary>Writes the value as JSON.</summary>
    public void WriteJson(IBufferWriter<byte> output) => JsonTarget.Write(this, output);

    /// <summary>Writes the value as JSON.</summary>
    public void WriteJson(Stream output) => JsonTarget.Write(this, output);

    /// <summary>Writes the value as JSON into a buffer. False if the buffer is too small.</summary>
    public bool TryWriteJson(Span<byte> destination, out int bytesWritten) => JsonTarget.TryWrite(this, destination, out bytesWritten);

    /// <summary>The value as JSON text.</summary>
    public string ToJson() => JsonTarget.ToText(this);

    /// <summary>The value as JSON in UTF-8 bytes.</summary>
    public byte[] ToJsonUtf8Bytes() => JsonTarget.ToBytes(this);

    /// <summary>Writes the value as JSON.</summary>
    public ValueTask WriteJsonAsync(Stream output, CancellationToken cancellationToken = default)
        => JsonTarget.WriteAsync(this, output, cancellationToken);

    /// <summary>Writes the value as JSON.</summary>
    public ValueTask WriteJsonAsync(PipeWriter output, CancellationToken cancellationToken = default)
        => JsonTarget.WriteAsync(this, output, cancellationToken);

    /// <summary>Writes values as an array while they come.</summary>
    public static ValueTask WriteJsonArrayAsync(Stream output, IAsyncEnumerable<JsonAny> values, CancellationToken cancellationToken = default)
        => JsonElements.WriteArrayAsync<JsonAny>(output, values, cancellationToken);

    /// <summary>Writes values as JSON lines while they come.</summary>
    public static ValueTask WriteJsonLinesAsync(Stream output, IAsyncEnumerable<JsonAny> values, CancellationToken cancellationToken = default)
        => JsonElements.WriteLinesAsync<JsonAny>(output, values, cancellationToken);

    /// <summary>A string, or null.</summary>
    public static JsonAny From(string? value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteString(value);
        return Finish(ref writer, output);
    }

    /// <summary>True or false.</summary>
    public static JsonAny From(bool value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteBoolean(value);
        return Finish(ref writer, output);
    }

    /// <summary>An integer.</summary>
    public static JsonAny From(long value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteNumber(value);
        return Finish(ref writer, output);
    }

    /// <summary>An integer that is not negative.</summary>
    public static JsonAny From(ulong value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteNumber(value);
        return Finish(ref writer, output);
    }

    /// <summary>A number.</summary>
    /// <exception cref="ArgumentException">The number is NaN or infinite.</exception>
    public static JsonAny From(double value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteNumber(value);
        return Finish(ref writer, output);
    }

    /// <summary>A number.</summary>
    /// <exception cref="ArgumentException">The number is NaN or infinite.</exception>
    public static JsonAny From(float value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteNumber(value);
        return Finish(ref writer, output);
    }

    /// <summary>A number.</summary>
    public static JsonAny From(decimal value)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteNumber(value);
        return Finish(ref writer, output);
    }

    /// <summary>A value of a type with [Json], or null.</summary>
    public static JsonAny From<T>(T? value)
        where T : IJson<T>
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        writer.WriteValue(value);
        return Finish(ref writer, output);
    }

    private static JsonAny Finish(ref JsonWriter writer, ArrayBufferWriter<byte> output)
    {
        writer.End();
        return new JsonAny(output.WrittenSpan.ToArray());
    }
}
