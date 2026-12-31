using System.Buffers.Binary;
using System.Numerics;

namespace Odinson.Reading;

// Finds where a string ends. Escapes are checked on the way, so that decoding them later needs no checks of their form.
internal static class StringScanner
{
    private const ulong EveryByte = 0x0101010101010101;
    private const ulong HighBits = 0x80 * EveryByte;

    // start is the first byte after the opening quote. The result is the closing quote's index, or where the error stands.
    public static int FindEnd(ReadOnlySpan<byte> json, int start, out TextTraits traits, out JsonError error)
    {
        traits = TextTraits.None;
        error = JsonError.None;
        int position = start;
        while (true)
        {
            position = FindStop(json, position, ref traits);
            if (position == json.Length)
            {
                error = JsonError.UnexpectedEnd;
                return position;
            }

            if (json[position] == '"')
                return position;

            if (json[position] != '\\')
            {
                error = JsonError.ControlCharacterInString;
                return position;
            }

            int length = EscapeReader.Read(json[position..], out _);
            if (length == 0)
            {
                error = JsonError.InvalidEscape;
                return position;
            }

            traits |= TextTraits.Escaped;
            position += length;
        }
    }

    // The next quote, backslash or control character, or the end.
    private static int FindStop(ReadOnlySpan<byte> json, int position, ref TextTraits traits)
    {
        ulong high = 0;
        while (json.Length - position >= sizeof(ulong))
        {
            ulong bytes = BinaryPrimitives.ReadUInt64LittleEndian(json[position..]);
            ulong quote = bytes ^ ('"' * EveryByte);
            ulong backslash = bytes ^ ('\\' * EveryByte);

            // The high bit of each byte that is one of the three. A borrow can only add bits above the first true one.
            ulong stops = (((quote - EveryByte) & ~quote) | ((backslash - EveryByte) & ~backslash) |
                ((bytes - (' ' * EveryByte)) & ~bytes)) & HighBits;
            if (stops != 0)
            {
                int before = BitOperations.TrailingZeroCount(stops) & ~7;
                high |= bytes & ((1UL << before) - 1);
                return Finish(position + (before >> 3), high, ref traits);
            }

            high |= bytes;
            position += sizeof(ulong);
        }

        while (position < json.Length && json[position] is not ((byte)'"' or (byte)'\\' or < (byte)' '))
            high |= json[position++];
        return Finish(position, high, ref traits);
    }

    private static int Finish(int position, ulong high, ref TextTraits traits)
    {
        if ((high & HighBits) != 0)
            traits |= TextTraits.NonAscii;
        return position;
    }
}
