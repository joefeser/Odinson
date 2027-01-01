using System;
using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Odinson.Reading;

// Reads the digits of an integer.
internal static class IntegerParser
{
    private const int FifthDigit = 4;
    private const int LongestDigits = 20;
    private const ulong SmallestOfLongest = 10_000_000_000_000_000_000;

    // The number of digits at the start of json, or 0 with an error. A fraction or an exponent is left standing, where no
    // value's end is expected.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Read(ReadOnlySpan<byte> json, out ulong magnitude, out JsonError error)
    {
        magnitude = 0;
        error = JsonError.None;
        int count = 0;

        // Most numbers are so short that reading eight digits at a time costs more than it saves. This byte need not belong to
        // the number: then the other way was not needed, and is right all the same.
        if (json.Length > FifthDigit + sizeof(ulong) && (uint)(json[FifthDigit] - '0') <= 9)
            count = ReadByEight(json, ref magnitude);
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

    // Ends at the last digit, or when fewer than eight bytes are left.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ReadByEight(ReadOnlySpan<byte> json, ref ulong magnitude)
    {
        int count = 0, digits = sizeof(ulong);
        while (digits == sizeof(ulong) && json.Length - count >= sizeof(ulong))
        {
            uint value = ReadEight(BinaryPrimitives.ReadUInt64LittleEndian(json[count..]), out digits);
            magnitude = magnitude * PowersOfTen[digits] + value;
            count += digits;
        }

        return count;
    }

    private static ReadOnlySpan<uint> PowersOfTen => [1, 10, 100, 1_000, 10_000, 100_000, 1_000_000, 10_000_000, 100_000_000];

    // How many of eight characters are digits before the first other one.
    public static int CountDigits(ulong characters)
    {
        // Digits become 0 to 9. Adding 118 then sets the high bit of every other byte. A carry can only reach bytes after one.
        ulong values = characters ^ 0x3030303030303030;
        ulong others = (values | (values + 0x7676767676767676)) & 0x8080808080808080;
        return BitOperations.TrailingZeroCount(others) >> 3;
    }

    // The value of the digits at the start of eight characters, and their number.
    private static uint ReadEight(ulong characters, out int digits)
    {
        digits = CountDigits(characters);
        if (digits == 0)
            return 0;

        ulong values = characters ^ 0x3030303030303030;

        // Zeros take the places before fewer than eight digits. Then pairs, fours and the whole become one number each.
        values <<= 64 - 8 * digits;
        values = (values * 10 + (values >> 8)) & 0x00FF00FF00FF00FF;
        values = (values * 100 + (values >> 16)) & 0x0000FFFF0000FFFF;
        return (uint)(values * 10_000 + (values >> 32));
    }
}
