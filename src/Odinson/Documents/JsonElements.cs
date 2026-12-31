using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Odinson.Documents;

/// <summary>For generated code: reads and writes many values one after another, as an array or as JSON lines.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonElements
{
    /// <summary>Reads an array element by element. The document null has no elements.</summary>
    public static IAsyncEnumerable<T?> ReadArrayAsync<T>(Stream utf8Json, CancellationToken cancellationToken)
        where T : IJson<T>
    {
        ArgumentNullException.ThrowIfNull(utf8Json);
        return ReadArrayElements<T>(utf8Json, cancellationToken);
    }

    /// <summary>Reads values with white space, such as a new line, between them.</summary>
    public static IAsyncEnumerable<T?> ReadLinesAsync<T>(Stream utf8Json, CancellationToken cancellationToken)
        where T : IJson<T>
    {
        ArgumentNullException.ThrowIfNull(utf8Json);
        return ReadLines<T>(utf8Json, cancellationToken);
    }

    /// <summary>Reads a whole array. The document null gives null.</summary>
    public static T?[]? ReadArray<T>(ReadOnlySpan<byte> utf8Json)
        where T : IJson<T>
    {
        var reader = new JsonReader(utf8Json);
        if (reader.TryReadNull())
        {
            reader.End();
            return null;
        }

        var values = new List<T?>();
        if (reader.StartArray())
        {
            do
                values.Add(JsonSource.ReadValue<T>(ref reader));
            while (reader.NextElement());
        }

        reader.End();
        return [.. values];
    }

    /// <summary>Writes values as an array.</summary>
    public static ValueTask WriteArrayAsync<T>(Stream output, IAsyncEnumerable<T?> values, CancellationToken cancellationToken)
        where T : IJson<T> => WriteAsync(output, values, ElementFraming.Array, cancellationToken);

    /// <summary>Writes values as JSON lines: each is followed by a new line.</summary>
    public static ValueTask WriteLinesAsync<T>(Stream output, IAsyncEnumerable<T?> values, CancellationToken cancellationToken)
        where T : IJson<T> => WriteAsync(output, values, ElementFraming.Lines, cancellationToken);

    private static async IAsyncEnumerable<T?> ReadArrayElements<T>(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
        where T : IJson<T>
    {
        using var input = new ElementInput(stream);
        await input.SkipByteOrderMarkAsync(cancellationToken).ConfigureAwait(false);
        int next = await input.PeekAsync(cancellationToken).ConfigureAwait(false);
        if (next == 'n')
        {
            input.ReadNull(await input.FindEndAsync(cancellationToken).ConfigureAwait(false));
        }
        else
        {
            if (next != '[')
                input.Fail(next, null);
            input.UseByte();
            next = await input.PeekAsync(cancellationToken).ConfigureAwait(false);
            for (long index = 0; next != ']'; index++)
            {
                int length = await input.FindEndAsync(cancellationToken).ConfigureAwait(false);
                yield return input.Read<T>(length, ElementFraming.Array.Depth, index);
                next = await input.PeekAsync(cancellationToken).ConfigureAwait(false);
                if (next == ']')
                    break;
                if (next != ',')
                    input.Fail(next, index);
                input.UseByte();

                // A value must follow. If a bracket does, reading it as a value fails.
                await input.PeekAsync(cancellationToken).ConfigureAwait(false);
                next = ',';
            }

            input.UseByte();
        }

        if (await input.PeekAsync(cancellationToken).ConfigureAwait(false) >= 0)
            input.FailAfterValue();
    }

    private static async IAsyncEnumerable<T?> ReadLines<T>(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
        where T : IJson<T>
    {
        using var input = new ElementInput(stream);
        await input.SkipByteOrderMarkAsync(cancellationToken).ConfigureAwait(false);
        while (await input.PeekAsync(cancellationToken).ConfigureAwait(false) >= 0)
            yield return input.Read<T>(await input.FindEndAsync(cancellationToken).ConfigureAwait(false), ElementFraming.Lines.Depth, index: null);
    }

    private static ValueTask WriteAsync<T>(Stream output, IAsyncEnumerable<T?> values, ElementFraming framing, CancellationToken cancellationToken)
        where T : IJson<T>
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(values);
        return new ElementOutput(output, framing).WriteAsync(values, cancellationToken);
    }
}
