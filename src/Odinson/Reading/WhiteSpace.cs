using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;

namespace Odinson.Reading;

// Passes over white space between values: one space after a colon, or a line's end and the next line's indentation.
internal static class WhiteSpace
{
    private const ulong EightSpaces = 0x2020202020202020;

    // A bit for each of the four bytes that are white space.
    private const ulong Characters = (1UL << ' ') | (1UL << '\n') | (1UL << '\r') | (1UL << '\t');

    // Moves position to the first byte that is not white space. The result is that byte, or -1 at the end.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Skip(ReadOnlySpan<byte> json, ref int position)
    {
        int next = position;
        if (json.Length - next > Vector128<byte>.Count + 1)
        {
            byte first = json[next];
            if (first == ' ' || first == '\n')
            {
                next++;
                if (first == '\n')
                    next += CountSpaces(ref Unsafe.Add(ref MemoryMarshal.GetReference(json), next));
                byte after = Unsafe.Add(ref MemoryMarshal.GetReference(json), next);
                if (after > ' ')
                {
                    position = next;
                    return after;
                }
            }
        }

        for (; (uint)next < (uint)json.Length; next++)
        {
            byte character = json[next];
            if (character > ' ' || ((1UL << character) & Characters) == 0)
            {
                position = next;
                return character;
            }
        }

        position = next;
        return -1;
    }

    // How many of 16 bytes are spaces before the first other one. ARM64 has no single instruction for a vector's mask.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CountSpaces(ref byte bytes)
    {
        if (!AdvSimd.IsSupported)
            return BitOperations.TrailingZeroCount(~Vector128.Equals(Vector128.LoadUnsafe(ref bytes), Vector128.Create((byte)' ')).ExtractMostSignificantBits());
        ulong others = Unsafe.ReadUnaligned<ulong>(ref bytes) ^ EightSpaces;
        return others != 0
            ? BitOperations.TrailingZeroCount(others) >> 3
            : 8 + (BitOperations.TrailingZeroCount(Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref bytes, sizeof(ulong))) ^ EightSpaces) >> 3);
    }
}
