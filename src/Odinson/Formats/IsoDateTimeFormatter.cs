using System.Buffers.Text;

namespace Odinson.Formats;

// Writes the ISO 8601 form that System.Text.Json writes: the round-trip format without the fraction's trailing zeros. The
// digits go straight to their places, which is less work than formatting with "O" and removing the zeros.
internal static class IsoDateTimeFormatter
{
    // Room for every value.
    public const int MaxLength = 33;

    public const int DateLength = 10;

    private const int OffsetLength = 6;
    private const int FractionStart = 19;
    private const int FractionDigits = 7;

    public static int Format(DateTime value, Span<byte> destination)
    {
        destination = destination[..MaxLength];
        // Only its offset stays, the rest is written over. TimeZoneInfo would bring much more code into a program.
        if (value.Kind == DateTimeKind.Local)
            Utf8Formatter.TryFormat(value, destination, out _, 'O');
        int length = FormatWithoutZone(value, destination);
        switch (value.Kind)
        {
            case DateTimeKind.Utc:
                destination[length] = (byte)'Z';
                return length + 1;
            case DateTimeKind.Local:
                destination[^OffsetLength..].CopyTo(destination[length..]);
                return length + OffsetLength;
            default:
                return length;
        }
    }

    public static int Format(DateTimeOffset value, Span<byte> destination)
    {
        destination = destination[..MaxLength];
        return FormatOffset(value.Offset, destination, FormatWithoutZone(value.DateTime, destination));
    }

    public static void FormatDate(DateOnly value, Span<byte> destination)
    {
        destination = destination[..DateLength];
        (int year, int month, int day) = value;
        PutTwoDigits(destination, 0, (uint)year / 100);
        PutTwoDigits(destination, 2, (uint)year % 100);
        destination[4] = (byte)'-';
        PutTwoDigits(destination, 5, (uint)month);
        destination[7] = (byte)'-';
        PutTwoDigits(destination, 8, (uint)day);
    }

    private static int FormatWithoutZone(DateTime value, Span<byte> destination)
    {
        FormatDate(DateOnly.FromDateTime(value), destination);
        ulong ticks = (ulong)value.TimeOfDay.Ticks;
        uint seconds = (uint)(ticks / TimeSpan.TicksPerSecond);
        destination[DateLength] = (byte)'T';
        PutTwoDigits(destination, 11, seconds / 3600);
        destination[13] = (byte)':';
        PutTwoDigits(destination, 14, seconds / 60 % 60);
        destination[16] = (byte)':';
        PutTwoDigits(destination, 17, seconds % 60);
        uint fraction = (uint)(ticks - (ulong)seconds * TimeSpan.TicksPerSecond);
        return fraction == 0 ? FractionStart : FormatFraction(fraction, destination);
    }

    private static int FormatFraction(uint fraction, Span<byte> destination)
    {
        int digits = FractionDigits;
        while (fraction % 10 == 0)
        {
            fraction /= 10;
            digits--;
        }

        destination[FractionStart] = (byte)'.';
        for (int at = FractionStart + digits; at > FractionStart; at--)
        {
            destination[at] = (byte)('0' + fraction % 10);
            fraction /= 10;
        }

        return FractionStart + 1 + digits;
    }

    private static int FormatOffset(TimeSpan offset, Span<byte> destination, int at)
    {
        int minutes = (int)(offset.Ticks / TimeSpan.TicksPerMinute);
        destination[at] = minutes < 0 ? (byte)'-' : (byte)'+';
        uint distance = (uint)Math.Abs(minutes);
        PutTwoDigits(destination, at + 1, distance / 60);
        destination[at + 3] = (byte)':';
        PutTwoDigits(destination, at + 4, distance % 60);
        return at + OffsetLength;
    }

    private static void PutTwoDigits(Span<byte> destination, int at, uint value)
    {
        uint tens = value / 10;
        destination[at] = (byte)('0' + tens);
        destination[at + 1] = (byte)('0' + value - tens * 10);
    }
}
