using System;
using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Text;

namespace Odinson.Reading;

// UTF-8 to UTF-16 for text with characters outside ASCII. Characters of three bytes, as in Chinese, Japanese and Korean, are
// turned five at a time, ASCII sixteen at a time and anything else one by one.
internal static class WideText
{
    // Ends at a backslash, at bytes that are not UTF-8, and when fewer than 16 bytes are left. The result is the number of bytes
    // read. A destination as long as utf8 always suffices.
    public static int Decode(ReadOnlySpan<byte> utf8, Span<char> destination, out int length)
    {
        ref byte source = ref MemoryMarshal.GetReference(utf8);
        ref ushort target = ref MemoryMarshal.GetReference(MemoryMarshal.Cast<char, ushort>(destination));
        int read = 0, written = 0;
        while (utf8.Length - read >= Vector128<byte>.Count && destination.Length - written >= Vector128<byte>.Count)
        {
            Vector128<byte> bytes = Vector128.LoadUnsafe(ref source, (nuint)read);
            uint others = (bytes | Vector128.Equals(bytes, Vector128.Create((byte)'\\'))).ExtractMostSignificantBits();
            if ((others & 1) == 0)
            {
                (Vector128<ushort> first, Vector128<ushort> second) = Vector128.Widen(bytes);
                first.StoreUnsafe(ref target, (nuint)written);
                second.StoreUnsafe(ref target, (nuint)(written + Vector128<ushort>.Count));
                int count = BitOperations.TrailingZeroCount(others | 1u << Vector128<byte>.Count);
                read += count;
                written += count;
                continue;
            }

            if (utf8[read] == '\\')
                break;

            int wide = ReadThreeByteCharacters(bytes, out Vector128<ushort> units);
            if (wide != 0)
            {
                units.StoreUnsafe(ref target, (nuint)written);
                read += 3 * wide;
                written += wide;
                continue;
            }

            if (Rune.DecodeFromUtf8(utf8[read..], out Rune rune, out int used) != OperationStatus.Done)
                break;
            read += used;
            written += rune.EncodeToUtf16(destination[written..]);
        }

        length = written;
        return read;
    }

    // How many characters of three bytes follow each other from the first byte on, at most five. units begins with them.
    private static int ReadThreeByteCharacters(Vector128<byte> bytes, out Vector128<ushort> units)
    {
        // 1110xxxx 10xxxxxx 10xxxxxx. The last byte is the sixth character's and always fits.
        Vector128<byte> fixedBits = Vector128.Create(0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, (byte)0);
        Vector128<byte> form = Vector128.Create(0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, (byte)0);
        int count = BitOperations.TrailingZeroCount(~Vector128.Equals(bytes & fixedBits, form).ExtractMostSignificantBits()) / 3;

        Vector128<ushort> starts = Vector128.ShuffleNative(bytes, Vector128.Create(0, 0, 3, 3, 6, 6, 9, 9, 12, 12, 12, 12, 12, 12, 12, (byte)12)).AsUInt16();
        Vector128<ushort> ends = Vector128.ShuffleNative(bytes, Vector128.Create(2, 1, 5, 4, 8, 7, 11, 10, 14, 13, 14, 13, 14, 13, 14, (byte)13)).AsUInt16();
        units = starts << 12 | (ends & Vector128.Create((ushort)0x3F00)) >> 2 | (ends & Vector128.Create((ushort)0x003F));

        // Below U+0800 two bytes are enough, and a surrogate is no character. Both are errors that the caller finds again.
        Vector128<ushort> wrong = Vector128.LessThan(units, Vector128.Create((ushort)0x0800))
            | Vector128.Equals(units & Vector128.Create((ushort)0xF800), Vector128.Create((ushort)0xD800));
        return BitOperations.TrailingZeroCount(wrong.ExtractMostSignificantBits() | 1u << count);
    }
}
