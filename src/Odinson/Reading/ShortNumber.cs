namespace Odinson.Reading;

// A number as an integer and how many of its digits stand after the point. Most numbers are short enough for that, and
// then their value follows from one exact operation. The others are left to the general parsers, which are slower.
internal readonly struct ShortNumber
{
    // As many digits always fit 64 bits. The sign and the point may come on top.
    private const int MaxDigits = 19;

    // The integers up to here are exact as a double, and so are the powers of ten below.
    private const ulong MaxExactInteger = 1UL << 53;

    private readonly ulong _digits;
    private readonly int _scale;
    private readonly bool _isNegative;

    private ShortNumber(ulong digits, int scale, bool isNegative)
    {
        _digits = digits;
        _scale = scale;
        _isNegative = isNegative;
    }

    private static ReadOnlySpan<double> PowersOfTen => [1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18];

    // The number has JSON's form already. False if it is too long or has an exponent.
    public static bool TryRead(ReadOnlySpan<byte> number, out ShortNumber result)
    {
        result = default;
        if (number.Length > MaxDigits)
            return false;

        ulong digits = 0;
        int point = number.Length - 1;
        int start = !number.IsEmpty && number[0] == '-' ? 1 : 0;
        for (int i = start; i < number.Length; i++)
        {
            uint digit = (uint)(number[i] - '0');
            if (digit <= 9)
                digits = (digits * 10) + digit;
            else if (number[i] == '.')
                point = i;
            else
                return false;
        }

        result = new ShortNumber(digits, number.Length - 1 - point, start != 0);
        return true;
    }

    public decimal ToDecimal() => new((int)_digits, (int)(_digits >> 32), 0, _isNegative, (byte)_scale);

    // Both numbers are exact, so the division rounds once, as it must.
    public bool TryGetDouble(out double value)
    {
        value = _digits / PowersOfTen[_scale];
        if (_isNegative)
            value = -value;
        return _digits <= MaxExactInteger;
    }
}
