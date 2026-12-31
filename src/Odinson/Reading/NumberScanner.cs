namespace Odinson.Reading;

// Finds where a number ends, by JSON's grammar.
internal static class NumberScanner
{
    // The number's length at the start of json, or 0 if there is none.
    public static int Measure(ReadOnlySpan<byte> json)
    {
        int position = !json.IsEmpty && json[0] == '-' ? 1 : 0;
        int whole = CountDigits(json[position..]);
        if (whole == 0 || (whole > 1 && json[position] == '0'))
            return 0;
        position += whole;

        if (position < json.Length && json[position] == '.')
        {
            int fraction = CountDigits(json[(position + 1)..]);
            if (fraction == 0)
                return 0;
            position += 1 + fraction;
        }

        if (position < json.Length && (json[position] | 0x20) == 'e')
        {
            position++;
            if (position < json.Length && json[position] is (byte)'+' or (byte)'-')
                position++;
            int exponent = CountDigits(json[position..]);
            if (exponent == 0)
                return 0;
            position += exponent;
        }

        return position;
    }

    private static int CountDigits(ReadOnlySpan<byte> json)
    {
        int count = 0;
        while (count < json.Length && (uint)(json[count] - '0') <= 9)
            count++;
        return count;
    }
}
