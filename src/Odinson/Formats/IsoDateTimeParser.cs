namespace Odinson.Formats;

// Reads the ISO 8601 forms that System.Text.Json accepts: a date, or a date and a time with optional seconds, a fraction
// of up to 16 digits, and an optional offset.
internal static class IsoDateTimeParser
{
    private const int DateLength = 10;
    private const int LongestFraction = 16;
    private const int TickDigits = 7;

    // The time as it stands in the text. Its offset is null if there is none, and isUtc says that it is written as Z.
    public static bool TryParse(ReadOnlySpan<byte> text, out DateTime time, out TimeSpan? offset, out bool isUtc)
    {
        offset = null;
        isUtc = false;
        if (!TryParseDate(text, out time))
            return false;
        text = text[DateLength..];
        if (text.IsEmpty)
            return true;

        if (text[0] != 'T' || !TryTakePair(ref text, 23, out int hour) || !TryTakeAfter(ref text, ':', 59, out int minute))
            return false;

        int second = 0;
        long fraction = 0;
        if (!text.IsEmpty && text[0] == ':')
        {
            if (!TryTakePair(ref text, 59, out second))
                return false;
            if (!text.IsEmpty && text[0] == '.' && !TryTakeFraction(ref text, out fraction))
                return false;
        }

        long ticks = time.Ticks + (hour * TimeSpan.TicksPerHour) + (minute * TimeSpan.TicksPerMinute) + (second * TimeSpan.TicksPerSecond) + fraction;
        time = new DateTime(ticks);
        return text.IsEmpty || TryParseOffset(text, out offset, out isUtc);
    }

    // The date at the start of text.
    public static bool TryParseDate(ReadOnlySpan<byte> text, out DateTime date)
    {
        date = default;
        if (text.Length < DateLength || text[4] != '-' || text[7] != '-' ||
            !TryReadPair(text, out int century) || !TryReadPair(text[2..], out int yearOfCentury) ||
            !TryReadPair(text[5..], out int month) || !TryReadPair(text[8..], out int day))
            return false;

        int year = (century * 100) + yearOfCentury;
        if (year == 0 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
            return false;
        date = new DateTime(year, month, day);
        return true;
    }

    private static bool TryParseOffset(ReadOnlySpan<byte> text, out TimeSpan? offset, out bool isUtc)
    {
        offset = null;
        isUtc = false;
        if (text[0] == 'Z')
        {
            offset = TimeSpan.Zero;
            isUtc = true;
            return text.Length == 1;
        }

        bool isNegative = text[0] == '-';
        int minute = 0;
        if ((!isNegative && text[0] != '+') || !TryTakePair(ref text, 14, out int hour) ||
            (!text.IsEmpty && !TryTakeAfter(ref text, ':', 59, out minute)) || !text.IsEmpty)
            return false;

        int minutes = (hour * 60) + minute;
        offset = TimeSpan.FromMinutes((long)(isNegative ? -minutes : minutes));
        return minutes <= 14 * 60;
    }

    private static bool TryTakeAfter(ref ReadOnlySpan<byte> text, char separator, int maximum, out int value)
    {
        value = 0;
        return !text.IsEmpty && text[0] == separator && TryTakePair(ref text, maximum, out value);
    }

    // Passes over one separator and two digits.
    private static bool TryTakePair(ref ReadOnlySpan<byte> text, int maximum, out int value)
    {
        value = 0;
        if (text.Length < 3 || !TryReadPair(text[1..], out value) || value > maximum)
            return false;
        text = text[3..];
        return true;
    }

    private static bool TryTakeFraction(ref ReadOnlySpan<byte> text, out long ticks)
    {
        ticks = 0;
        int count = 0;
        while (count + 1 < text.Length && (uint)(text[count + 1] - '0') <= 9)
        {
            if (count < TickDigits)
                ticks = (ticks * 10) + (text[count + 1] - '0');
            count++;
        }

        for (int i = count; i < TickDigits; i++)
            ticks *= 10;
        text = text[(count + 1)..];
        return count is >= 1 and <= LongestFraction;
    }

    private static bool TryReadPair(ReadOnlySpan<byte> text, out int value)
    {
        uint tens = (uint)(text[0] - '0');
        uint ones = (uint)(text[1] - '0');
        value = (int)((tens * 10) + ones);
        return tens <= 9 && ones <= 9;
    }
}
