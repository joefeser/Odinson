using System.Buffers.Text;

namespace Odinson.Formats;

// Writes the ISO 8601 form that System.Text.Json writes: the round-trip format without the fraction's trailing zeros.
internal static class IsoDateTimeFormatter
{
    // Room for every value.
    public const int MaxLength = 33;

    private const int FractionStart = 19;
    private const int FractionEnd = 27;

    public static int Format(DateTime value, Span<byte> destination)
    {
        Utf8Formatter.TryFormat(value, destination, out int length, 'O');
        return Trim(destination, length);
    }

    public static int Format(DateTimeOffset value, Span<byte> destination)
    {
        Utf8Formatter.TryFormat(value, destination, out int length, 'O');
        return Trim(destination, length);
    }

    private static int Trim(Span<byte> text, int length)
    {
        int end = FractionEnd;
        while (text[end - 1] == '0')
            end--;
        if (text[end - 1] == '.')
            end = FractionStart;
        text[FractionEnd..length].CopyTo(text[end..]);
        return end + length - FractionEnd;
    }
}
