using System.Buffers;
using System.ComponentModel;
using System.Text;

namespace Odinson.Documents;

/// <summary>For generated code: writes whole documents to the places they go to.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonTarget
{
    /// <summary>Writes a document to an output that grows.</summary>
    public static void Write<T>(T value, IBufferWriter<byte> output)
        where T : IJson<T>
    {
        var writer = new JsonWriter(output);
        value.WriteJson(ref writer);
        writer.End();
    }

    /// <summary>Writes a document into a buffer. False if it is too small.</summary>
    public static bool TryWrite<T>(T value, Span<byte> destination, out int bytesWritten)
        where T : IJson<T>
    {
        var writer = new JsonWriter(destination);
        value.WriteJson(ref writer);
        return writer.TryEnd(out bytesWritten);
    }

    /// <summary>Writes a document to a stream.</summary>
    public static void Write<T>(T value, Stream output)
        where T : IJson<T>
    {
        ArgumentNullException.ThrowIfNull(output);
        using var buffer = new PooledOutput();
        Write(value, buffer);
        output.Write(buffer.Written);
    }

    /// <summary>Writes a document as text.</summary>
    public static string ToText<T>(T value)
        where T : IJson<T>
    {
        using var buffer = new PooledOutput();
        Write(value, buffer);
        return Encoding.UTF8.GetString(buffer.Written);
    }

    /// <summary>Writes a document as bytes.</summary>
    public static byte[] ToBytes<T>(T value)
        where T : IJson<T>
    {
        using var buffer = new PooledOutput();
        Write(value, buffer);
        return buffer.Written.ToArray();
    }
}
