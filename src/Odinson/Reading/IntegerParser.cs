namespace Odinson.Reading;

// Reads the digits of an integer.
internal static class IntegerParser
{
    private const int LongestDigits = 20;
    private const ulong SmallestOfLongest = 10_000_000_000_000_000_000;

    // The number of digits at the start of json, or 0 with an error. A fraction or an exponent is left standing, where no
    // value's end is expected.
    public static int Read(ReadOnlySpan<byte> json, out ulong magnitude, out JsonError error)
    {
        magnitude = 0;
        error = JsonError.None;
        int count = 0;
        uint digit;
        while (count < json.Length && (digit = (uint)(json[count] - '0')) <= 9)
        {
            magnitude = magnitude * 10 + digit;
            count++;
        }

        if (count == 0 || (count > 1 && json[0] == '0'))
        {
            error = JsonError.InvalidNumber;
            return 0;
        }

        // The largest ulong has 20 digits and begins with 1. A larger number of that form has wrapped to a small one.
        if (count > LongestDigits || (count == LongestDigits && (json[0] != '1' || magnitude < SmallestOfLongest)))
        {
            error = JsonError.NumberOutOfRange;
            return 0;
        }

        return count;
    }
}
