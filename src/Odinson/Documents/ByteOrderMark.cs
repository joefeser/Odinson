namespace Odinson.Documents;

// The three bytes that some programs put before UTF-8 text.
internal static class ByteOrderMark
{
    public const int Length = 3;

    private static ReadOnlySpan<byte> Bytes => [0xEF, 0xBB, 0xBF];

    public static int LengthIn(ReadOnlySpan<byte> json) => json.StartsWith(Bytes) ? Length : 0;

    // Whether more bytes are needed to tell.
    public static bool MayStart(ReadOnlySpan<byte> json) => json.Length < Length && Bytes.StartsWith(json);
}
