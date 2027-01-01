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
    // Shorter text is left as it is.
    public const int Step = 16;

    private const int WideCharacters = 5;

    // Ends at a backslash, at bytes that are not UTF-8, and when fewer than 16 bytes are left. The result is the number of bytes
    // read. A destination as long as utf8 always suffices.
    public static int Decode(ReadOnlySpan<byte> utf8, Span<char> destination, out int length)
    {
        ref byte source = ref MemoryMarshal.GetReference(utf8);
        ref ushort target = ref MemoryMarshal.GetReference(MemoryMarshal.Cast<char, ushort>(destination));
        int read = 0, written = 0;
        while (utf8.Length - read >= Step && destination.Length - written >= Step)
        {
            Vector128<byte> bytes = Vector128.LoadUnsafe(ref source, (nuint)read);

            // 1110xxxx 10xxxxxx 10xxxxxx. The last byte is the sixth character's and always fits.
            Vector128<byte> form = Vector128.Create(0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, 0xE0, 0x80, 0x80, (byte)0);
            Vector128<byte> fixedBits = Vector128.Create(0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, 0xF0, 0xC0, 0xC0, (byte)0);
            Vector128<byte> right = Vector128.Equals(bytes & fixedBits, form);
            if (right == Vector128<byte>.AllBitsSet)
            {
                Vector128<ushort> units = Join(bytes);
                if (Wrong(units) == Vector128<ushort>.Zero)
                {
                    // A constant step: the next one need not wait for a count.
                    units.StoreUnsafe(ref target, (nuint)written);
                    read += 3 * WideCharacters;
                    written += WideCharacters;
                    continue;
                }
            }

            byte next = utf8[read];
            if (next < 0x80)
            {
                uint others = (bytes | Vector128.Equals(bytes, Vector128.Create((byte)'\\'))).ExtractMostSignificantBits();
                (Vector128<ushort> first, Vector128<ushort> second) = Vector128.Widen(bytes);
                first.StoreUnsafe(ref target, (nuint)written);
                second.StoreUnsafe(ref target, (nuint)(written + Step / 2));
                int count = BitOperations.TrailingZeroCount(others | 1u << Step);
                read += count;
                written += count;
                if (next == '\\')
                    break;
                continue;
            }

            if ((next & 0xF0) == 0xE0)
            {
                Vector128<ushort> units = Join(bytes);
                int count = BitOperations.TrailingZeroCount(~right.ExtractMostSignificantBits()) / 3;
                uint ends = Wrong(units).ExtractMostSignificantBits() | 1u << count;

                // Not by comparing the count with 0: .NET 10 and 11 get that wrong on x64 processors without BMI1 and in Native AOT.
                if ((ends & 1) != 0)
                    break;
                count = BitOperations.TrailingZeroCount(ends);
                units.StoreUnsafe(ref target, (nuint)written);
                read += 3 * count;
                written += count;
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

    // The code units of five characters of three bytes each. The fifth is there four times.
    private static Vector128<ushort> Join(Vector128<byte> bytes)
    {
        Vector128<ushort> starts = Vector128.ShuffleNative(bytes, Vector128.Create(0, 0, 3, 3, 6, 6, 9, 9, 12, 12, 12, 12, 12, 12, 12, (byte)12)).AsUInt16();
        Vector128<ushort> ends = Vector128.ShuffleNative(bytes, Vector128.Create(2, 1, 5, 4, 8, 7, 11, 10, 14, 13, 14, 13, 14, 13, 14, (byte)13)).AsUInt16();
        return starts << 12 | (ends & Vector128.Create((ushort)0x3F00)) >> 2 | (ends & Vector128.Create((ushort)0x003F));
    }

    // Below U+0800 two bytes are enough, and a surrogate is no character. Both are errors.
    private static Vector128<ushort> Wrong(Vector128<ushort> units) =>
        Vector128.LessThan(units, Vector128.Create((ushort)0x0800)) | Vector128.Equals(units & Vector128.Create((ushort)0xF800), Vector128.Create((ushort)0xD800));
}
