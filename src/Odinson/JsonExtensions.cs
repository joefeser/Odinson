using System.Buffers;
using System.IO.Pipelines;
using System.Text.Json;
using Odinson.Documents;

namespace Odinson;

/// <summary>What every type with [Json] has besides its generated methods, and those methods for code that is generic over such
/// types.</summary>
public static class JsonExtensions
{
    extension<T>(T)
        where T : IJson<T>
    {
        /// <summary>Reads a value from JSON as UTF-8 bytes, without an exception if the JSON is wrong or does not fit the type.</summary>
        /// <param name="utf8Json">The whole document.</param>
        /// <param name="value">The value, or the default after an error. The document null gives a class the value null, which is
        /// not an error, so the result is true. For a struct it is an error.</param>
        /// <returns>Whether the document was read.</returns>
        public static bool TryFromJson(ReadOnlySpan<byte> utf8Json, out T? value) => JsonSource.TryRead(utf8Json, out value, out _, out _);

        /// <summary>Reads a value from JSON as UTF-8 bytes, and says what is wrong and where if the JSON is wrong or does not fit the
        /// type.</summary>
        /// <param name="utf8Json">The whole document.</param>
        /// <param name="value">The value, or the default after an error. The document null gives a class the value null, which is
        /// not an error, so the result is true. For a struct it is an error.</param>
        /// <param name="error">What is wrong, or None.</param>
        /// <param name="bytePosition">Where it is, counted from the first byte of the document. 0 without an error.</param>
        /// <returns>Whether the document was read.</returns>
        public static bool TryFromJson(ReadOnlySpan<byte> utf8Json, out T? value, out JsonError error, out int bytePosition) =>
            JsonSource.TryRead(utf8Json, out value, out error, out bytePosition);

        /// <summary>Reads a value from JSON text, without an exception if the JSON is wrong or does not fit the type.</summary>
        /// <param name="json">The whole document.</param>
        /// <param name="value">The value, or the default after an error. The document null gives a class the value null, which is
        /// not an error, so the result is true. For a struct it is an error.</param>
        /// <returns>Whether the document was read.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        public static bool TryFromJson(string json, out T? value) => JsonSource.TryRead(json, out value, out _, out _);

        /// <summary>Reads a value from JSON text, and says what is wrong and where if the JSON is wrong or does not fit the type.</summary>
        /// <param name="json">The whole document.</param>
        /// <param name="value">The value, or the default after an error. The document null gives a class the value null, which is
        /// not an error, so the result is true. For a struct it is an error.</param>
        /// <param name="error">What is wrong, or None.</param>
        /// <param name="position">Where it is, as an index into the text. 0 without an error.</param>
        /// <returns>Whether the document was read.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        public static bool TryFromJson(string json, out T? value, out JsonError error, out int position) =>
            JsonSource.TryRead(json, out value, out error, out position);
    }

    /// <summary>Reads a value from JSON as UTF-8 bytes.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="utf8Json">The whole document.</param>
    /// <returns>The value. The document null gives the default of a class, and is an error for a struct.</returns>
    /// <exception cref="JsonException">The JSON is wrong or does not fit the type.</exception>
    public static T? FromJson<T>(ReadOnlySpan<byte> utf8Json)
        where T : IJson<T> => JsonSource.Read<T>(utf8Json);

    /// <summary>Reads a value from JSON as UTF-8 bytes in segments.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="utf8Json">The whole document.</param>
    /// <returns>The value. The document null gives the default of a class, and is an error for a struct.</returns>
    /// <exception cref="JsonException">The JSON is wrong or does not fit the type.</exception>
    public static T? FromJson<T>(in ReadOnlySequence<byte> utf8Json)
        where T : IJson<T> => JsonSource.Read<T>(in utf8Json);

    /// <summary>Reads a value from JSON text.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="json">The whole document.</param>
    /// <returns>The value. The document null gives the default of a class, and is an error for a struct.</returns>
    /// <exception cref="JsonException">The JSON is wrong or does not fit the type.</exception>
    public static T? FromJson<T>(string json)
        where T : IJson<T> => JsonSource.Read<T>(json);

    /// <summary>Reads a value from a stream of JSON, to the stream's end.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="utf8Json">The stream, which stays open.</param>
    /// <returns>The value. The document null gives the default of a class, and is an error for a struct.</returns>
    /// <exception cref="JsonException">The JSON is wrong or does not fit the type.</exception>
    public static T? FromJson<T>(Stream utf8Json)
        where T : IJson<T> => JsonSource.Read<T>(utf8Json);

    /// <summary>Reads a value from a stream of JSON, to the stream's end.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="utf8Json">The stream, which stays open.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The value. The document null gives the default of a class, and is an error for a struct.</returns>
    /// <exception cref="JsonException">The JSON is wrong or does not fit the type.</exception>
    public static ValueTask<T?> FromJsonAsync<T>(Stream utf8Json, CancellationToken cancellationToken = default)
        where T : IJson<T> => JsonSource.ReadAsync<T>(utf8Json, cancellationToken);

    /// <summary>Reads a value from a pipe of JSON, to the pipe's end.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="utf8Json">The pipe's reader, which is not completed.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The value. The document null gives the default of a class, and is an error for a struct.</returns>
    /// <exception cref="JsonException">The JSON is wrong or does not fit the type.</exception>
    public static ValueTask<T?> FromJsonAsync<T>(PipeReader utf8Json, CancellationToken cancellationToken = default)
        where T : IJson<T> => JsonSource.ReadAsync<T>(utf8Json, cancellationToken);

    /// <summary>Writes the value as JSON.</summary>
    /// <param name="value">What to write.</param>
    /// <param name="output">Takes the UTF-8 bytes.</param>
    public static void WriteJson<T>(this T value, IBufferWriter<byte> output)
        where T : IJson<T> => JsonTarget.Write(value, output);

    /// <summary>Writes the value as JSON.</summary>
    /// <param name="value">What to write.</param>
    /// <param name="output">Takes the UTF-8 bytes, and stays open.</param>
    public static void WriteJson<T>(this T value, Stream output)
        where T : IJson<T> => JsonTarget.Write(value, output);

    /// <summary>Writes the value as JSON into a buffer.</summary>
    /// <param name="value">What to write.</param>
    /// <param name="destination">Takes the UTF-8 bytes.</param>
    /// <param name="bytesWritten">How many there are, or 0 if the buffer is too small.</param>
    /// <returns>False if the buffer is too small.</returns>
    public static bool TryWriteJson<T>(this T value, Span<byte> destination, out int bytesWritten)
        where T : IJson<T> => JsonTarget.TryWrite(value, destination, out bytesWritten);

    /// <summary>The value as JSON text.</summary>
    /// <param name="value">What to write.</param>
    /// <returns>The whole document.</returns>
    public static string ToJson<T>(this T value)
        where T : IJson<T> => JsonTarget.ToText(value);

    /// <summary>The value as JSON in UTF-8 bytes.</summary>
    /// <param name="value">What to write.</param>
    /// <returns>The whole document.</returns>
    public static byte[] ToJsonUtf8Bytes<T>(this T value)
        where T : IJson<T> => JsonTarget.ToBytes(value);

    /// <summary>Writes the value as JSON.</summary>
    /// <param name="value">What to write.</param>
    /// <param name="output">Takes the UTF-8 bytes, and stays open.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The work.</returns>
    public static ValueTask WriteJsonAsync<T>(this T value, Stream output, CancellationToken cancellationToken = default)
        where T : IJson<T> => JsonTarget.WriteAsync(value, output, cancellationToken);

    /// <summary>Writes the value as JSON and flushes the pipe.</summary>
    /// <param name="value">What to write.</param>
    /// <param name="output">The pipe's writer, which is not completed.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The work.</returns>
    public static ValueTask WriteJsonAsync<T>(this T value, PipeWriter output, CancellationToken cancellationToken = default)
        where T : IJson<T> => JsonTarget.WriteAsync(value, output, cancellationToken);
}
