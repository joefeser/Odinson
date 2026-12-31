namespace Odinson.Writing;

// Writes the decimals that people use, such as prices. The others are left to the general formatter, which is slower.
internal static class ShortDecimalFormatter
{
    // A sign, a point and the digits: ten of the number and up to 28 after the point.
    public const int MaxLength = 40;

    private const int ScaleShift = 16;

    // The text stands at the end of destination, from start. False if the number has more than 32 bits, or is zero, which has a sign too.
    public static bool TryFormat(decimal value, Span<byte> destination, out int start)
    {
        start = MaxLength;
        Span<int> parts = stackalloc int[4];
        decimal.GetBits(value, parts);
        uint digits = (uint)parts[0];
        if (digits == 0 || (parts[1] | parts[2]) != 0)
            return false;

        int scale = parts[3] >> ScaleShift & 0xFF;
        for (int i = 0; i < scale; i++)
            destination[--start] = TakeDigit(ref digits);
        if (scale > 0)
            destination[--start] = (byte)'.';
        do
            destination[--start] = TakeDigit(ref digits);
        while (digits != 0);
        if (parts[3] < 0)
            destination[--start] = (byte)'-';
        return true;
    }

    private static byte TakeDigit(ref uint number)
    {
        uint rest = number / 10;
        uint digit = number - (rest * 10);
        number = rest;
        return (byte)('0' + digit);
    }
}
