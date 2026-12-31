using System.Buffers;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Unicode;

namespace Odinson.Documents;

/// <summary>For generated code: reads whole documents from the places they come from.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonSource
{
    private const int LongestCharacter = 3;

    private static ReadOnlySpan<byte> ByteOrderMark => [0xEF, 0xBB, 0xBF];

    /// <summary>Reads a document. Null gives the default of a class and is an error for a struct.</summary>
    public static T? Read<T>(ReadOnlySpan<byte> utf8Json)
        where T : IJson<T>
    {
        var reader = new JsonReader(utf8Json);
        T? value = default(T) is null && reader.TryReadNull() ? default : T.ReadJson(ref reader);
        reader.End();
        return value;
    }

    /// <summary>Reads a document. Several segments are copied together first.</summary>
    public static T? Read<T>(in ReadOnlySequence<byte> utf8Json)
        where T : IJson<T>
    {
        if (utf8Json.IsSingleSegment)
            return Read<T>(utf8Json.FirstSpan);

        int length = checked((int)utf8Json.Length);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            utf8Json.CopyTo(buffer);
            return Read<T>(buffer.AsSpan(0, length));
        }
        finally
        {
            SharedBuffer.Return(buffer, length);
        }
    }

    /// <summary>Reads a document from text.</summary>
    public static T? Read<T>(string json)
        where T : IJson<T>
    {
        ArgumentNullException.ThrowIfNull(json);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(checked(json.Length * LongestCharacter));
        int length = 0;
        try
        {
            if (Utf8.FromUtf16(json, buffer, out _, out length, replaceInvalidSequences: false) != OperationStatus.Done)
                throw new JsonException("The text contains half of a surrogate pair.");
            return Read<T>(buffer.AsSpan(0, length));
        }
        finally
        {
            SharedBuffer.Return(buffer, length);
        }
    }

    /// <summary>Reads a document from a stream to its end.</summary>
    public static T? Read<T>(Stream utf8Json)
        where T : IJson<T>
    {
        ArgumentNullException.ThrowIfNull(utf8Json);
        using var buffer = new PooledOutput();
        int read;
        do
        {
            read = utf8Json.Read(buffer.GetSpan());
            buffer.Advance(read);
        }
        while (read > 0);

        return Read<T>(WithoutByteOrderMark(buffer.Written));
    }

    private static ReadOnlySpan<byte> WithoutByteOrderMark(ReadOnlySpan<byte> json) =>
        json.StartsWith(ByteOrderMark) ? json[ByteOrderMark.Length..] : json;
}
