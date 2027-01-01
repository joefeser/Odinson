using System.Buffers;
using System.ComponentModel;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;

namespace Odinson.Documents;

/// <summary>For generated code: reads and writes documents of a type that an assembly lists. Each method does what the one of
/// the same name does for a type with [Json].</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonHolders
{
    /// <summary>Reads a document.</summary>
    public static T? Read<T, THolder>(ReadOnlySpan<byte> utf8Json)
        where THolder : struct, IJsonHolder<T, THolder> => JsonSource.Read<THolder>(utf8Json).Value;

    /// <summary>Reads a document in segments.</summary>
    public static T? Read<T, THolder>(in ReadOnlySequence<byte> utf8Json)
        where THolder : struct, IJsonHolder<T, THolder> => JsonSource.Read<THolder>(in utf8Json).Value;

    /// <summary>Reads a document from text.</summary>
    public static T? Read<T, THolder>(string json)
        where THolder : struct, IJsonHolder<T, THolder> => JsonSource.Read<THolder>(json).Value;

    /// <summary>Reads a document from a stream to its end.</summary>
    public static T? Read<T, THolder>(Stream utf8Json)
        where THolder : struct, IJsonHolder<T, THolder> => JsonSource.Read<THolder>(utf8Json).Value;

    /// <summary>Reads a document without an exception if it is wrong.</summary>
    public static bool TryRead<T, THolder>(ReadOnlySpan<byte> utf8Json, out T? value, out JsonError error, out int bytePosition)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        bool isRead = JsonSource.TryRead(utf8Json, out THolder holder, out error, out bytePosition);
        value = holder.Value;
        return isRead;
    }

    /// <summary>Reads a document from text without an exception if it is wrong.</summary>
    public static bool TryRead<T, THolder>(string json, out T? value, out JsonError error, out int position)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        bool isRead = JsonSource.TryRead(json, out THolder holder, out error, out position);
        value = holder.Value;
        return isRead;
    }

    /// <summary>Reads a document from a stream to its end.</summary>
    public static ValueTask<T?> ReadAsync<T, THolder>(Stream utf8Json, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder> => TakeOut<T, THolder>(JsonSource.ReadAsync<THolder>(utf8Json, cancellationToken));

    /// <summary>Reads a document from a pipe to its end.</summary>
    public static ValueTask<T?> ReadAsync<T, THolder>(PipeReader utf8Json, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder> => TakeOut<T, THolder>(JsonSource.ReadAsync<THolder>(utf8Json, cancellationToken));

    /// <summary>Reads a whole array.</summary>
    public static T?[]? ReadArray<T, THolder>(ReadOnlySpan<byte> utf8Json)
        where THolder : struct, IJsonHolder<T, THolder> =>
        JsonElements.ReadArray<THolder>(utf8Json) is { } holders ? Array.ConvertAll(holders, static holder => holder.Value) : null;

    /// <summary>Reads an array element by element.</summary>
    public static IAsyncEnumerable<T?> ReadArrayAsync<T, THolder>(Stream utf8Json, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder> => TakeOut<T, THolder>(JsonElements.ReadArrayAsync<THolder>(utf8Json, cancellationToken));

    /// <summary>Reads JSON lines one by one.</summary>
    public static IAsyncEnumerable<T?> ReadLinesAsync<T, THolder>(Stream utf8Json, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder> => TakeOut<T, THolder>(JsonElements.ReadLinesAsync<THolder>(utf8Json, cancellationToken));

    /// <summary>Writes a document to an output that grows.</summary>
    public static void Write<T, THolder>(T value, IBufferWriter<byte> output)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.Write(Hold<T, THolder>(value), output);

    /// <summary>Writes a document into a buffer. False if it is too small.</summary>
    public static bool TryWrite<T, THolder>(T value, Span<byte> destination, out int bytesWritten)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.TryWrite(Hold<T, THolder>(value), destination, out bytesWritten);

    /// <summary>Writes a document to a stream.</summary>
    public static void Write<T, THolder>(T value, Stream output)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.Write(Hold<T, THolder>(value), output);

    /// <summary>Writes a document to a stream.</summary>
    public static ValueTask WriteAsync<T, THolder>(T value, Stream output, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.WriteAsync(Hold<T, THolder>(value), output, cancellationToken);

    /// <summary>Writes a document to a pipe and flushes it.</summary>
    public static ValueTask WriteAsync<T, THolder>(T value, PipeWriter output, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.WriteAsync(Hold<T, THolder>(value), output, cancellationToken);

    /// <summary>Writes a document as text.</summary>
    public static string ToText<T, THolder>(T value)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.ToText(Hold<T, THolder>(value));

    /// <summary>Writes a document as bytes.</summary>
    public static byte[] ToBytes<T, THolder>(T value)
        where THolder : struct, IJsonHolder<T, THolder> => JsonTarget.ToBytes(Hold<T, THolder>(value));

    /// <summary>Writes values as an array while they come.</summary>
    public static ValueTask WriteArrayAsync<T, THolder>(Stream output, IAsyncEnumerable<T?> values, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(values);
        return JsonElements.WriteArrayAsync(output, Hold<T, THolder>(values), cancellationToken);
    }

    /// <summary>Writes values as JSON lines while they come.</summary>
    public static ValueTask WriteLinesAsync<T, THolder>(Stream output, IAsyncEnumerable<T?> values, CancellationToken cancellationToken)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(values);
        return JsonElements.WriteLinesAsync(output, Hold<T, THolder>(values), cancellationToken);
    }

    // An extension method can be called on null. The document null is not what the caller meant.
    private static THolder Hold<T, THolder>(T value)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        ArgumentNullException.ThrowIfNull(value);
        return THolder.Hold(value);
    }

    // The token of the one who takes the values goes on to the one who makes them.
    private static async IAsyncEnumerable<THolder> Hold<T, THolder>(IAsyncEnumerable<T?> values, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        await foreach (T? value in values.WithCancellation(cancellationToken).ConfigureAwait(false))
            yield return THolder.Hold(value);
    }

    private static async ValueTask<T?> TakeOut<T, THolder>(ValueTask<THolder> holder)
        where THolder : struct, IJsonHolder<T, THolder> => (await holder.ConfigureAwait(false)).Value;

    private static async IAsyncEnumerable<T?> TakeOut<T, THolder>(IAsyncEnumerable<THolder> holders, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        where THolder : struct, IJsonHolder<T, THolder>
    {
        await foreach (THolder holder in holders.WithCancellation(cancellationToken).ConfigureAwait(false))
            yield return holder.Value;
    }
}
