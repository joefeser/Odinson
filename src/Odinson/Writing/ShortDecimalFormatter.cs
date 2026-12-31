namespace Odinson.Writing;

// Writes the decimals that people use, such as prices. The others are left to the general formatter, which is slower.
internal static class ShortDecimalFormatter
{
    // A sign, a point and the digits.
    private const int MaxLength = sizeof(ulong);

    private const int ScaleShift = 16;

    // The first character of text is its lowest byte. It is made in a register, because reading bytes back from memory right
    // after they were written one by one is slow. False if there are more than eight, or if the number is zero, which has a
    // sign too.
    public static bool TryFormat(decimal value, out ulong text, out int length)
    {
        text = 0;
        length = 0;
        Span<int> parts = stackalloc int[4];
        decimal.GetBits(value, parts);
        uint digits = (uint)parts[0];
        int scale = parts[3] >> ScaleShift & 0xFF;
        if (digits == 0 || (parts[1] | parts[2]) != 0 || scale > MaxLength)
            return false;

        for (; length < scale; length++)
            text = text << 8 | TakeDigit(ref digits);
        if (scale > 0)
        {
            text = text << 8 | '.';
            length++;
        }

        do
        {
            text = text << 8 | TakeDigit(ref digits);
            length++;
        }
        while (digits != 0);
        if (parts[3] < 0)
        {
            text = text << 8 | '-';
            length++;
        }

        return length <= MaxLength;
    }

    private static uint TakeDigit(ref uint number)
    {
        uint rest = number / 10;
        uint digit = number - (rest * 10);
        number = rest;
        return '0' + digit;
    }
}
