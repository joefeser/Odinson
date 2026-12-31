using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.CompilerServices;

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

        // An indentation of more than one level is worth reading as a word.
        if (json.Length - next > sizeof(ulong) && json[next] == '\n' && json[next + 4] == ' ')
            next += 1 + (BitOperations.TrailingZeroCount(BinaryPrimitives.ReadUInt64LittleEndian(json[(next + 1)..]) ^ EightSpaces) / 8);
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
}
