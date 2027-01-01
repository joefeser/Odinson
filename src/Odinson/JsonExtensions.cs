using Odinson.Documents;

namespace Odinson;

/// <summary>What every type with [Json] has besides its generated methods.</summary>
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
    }
}
