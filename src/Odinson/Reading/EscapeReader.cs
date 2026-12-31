namespace Odinson.Reading;

// Reads one escape, such as \n or \u00e9.
internal static class EscapeReader
{
    // escape begins with the backslash. The result is the escape's length, or 0 if it is not one. A \u escape gives one
    // UTF-16 code unit, which may be half of a surrogate pair.
    public static int Read(ReadOnlySpan<byte> escape, out char value)
    {
        value = '\0';
        if (escape.Length < 2)
            return 0;

        switch (escape[1])
        {
            case (byte)'"': value = '"'; return 2;
            case (byte)'\\': value = '\\'; return 2;
            case (byte)'/': value = '/'; return 2;
            case (byte)'b': value = '\b'; return 2;
            case (byte)'f': value = '\f'; return 2;
            case (byte)'n': value = '\n'; return 2;
            case (byte)'r': value = '\r'; return 2;
            case (byte)'t': value = '\t'; return 2;
            case (byte)'u': return ReadCodeUnit(escape, out value);
            default: return 0;
        }
    }

    private static int ReadCodeUnit(ReadOnlySpan<byte> escape, out char value)
    {
        const int Length = 6;
        value = '\0';
        if (escape.Length < Length)
            return 0;

        int unit = 0;
        for (int i = 2; i < Length; i++)
        {
            int digit = HexDigit(escape[i]);
            if (digit < 0)
                return 0;
            unit = (unit << 4) | digit;
        }

        value = (char)unit;
        return Length;
    }

    private static int HexDigit(byte digit) => digit switch
    {
        >= (byte)'0' and <= (byte)'9' => digit - '0',
        >= (byte)'a' and <= (byte)'f' => digit - 'a' + 10,
        >= (byte)'A' and <= (byte)'F' => digit - 'A' + 10,
        _ => -1,
    };
}
