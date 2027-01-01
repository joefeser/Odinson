using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Odinson.Writing;

// Writes runs of text outside ASCII, where each character becomes \u and four digits.
internal static class CodeUnitEscapes
{
    public const int Length = 6;

    // Four characters become 24 bytes in two stores of sixteen, of which the last four are written over or spare.
    private const int Spare = 4;

    // Writes the characters at the start of text that are outside ASCII and not half of a surrogate pair, as many as fit.
    // The result is their number.
    public static int Write(ReadOnlySpan<char> text, Span<byte> destination)
    {
        ref ushort source = ref Unsafe.As<char, ushort>(ref MemoryMarshal.GetReference(text));
        ref byte target = ref MemoryMarshal.GetReference(destination);
        int count = 0;
        int ends = Math.Min(text.Length, (destination.Length - Spare) / Length);
        for (; ends - count >= Vector128<ushort>.Count; count += Vector128<ushort>.Count)
        {
            Vector128<ushort> units = Vector128.LoadUnsafe(ref source, (nuint)count);
            if (Vector128.LessThanAny(units, Vector128.Create((ushort)128)) ||
                Vector128.EqualsAny(units & Vector128.Create((ushort)0xF800), Vector128.Create((ushort)0xD800)))
            {
                break;
            }

            ref byte place = ref Unsafe.Add(ref target, count * Length);
            (Vector128<byte> first, Vector128<byte> second) = ToDigits(units);
            WriteFour(first, ref place);
            WriteFour(second, ref Unsafe.Add(ref place, 4 * Length));
        }

        ends = Math.Min(text.Length, destination.Length / Length);
        while (count < ends && text[count] >= 128 && !char.IsSurrogate(text[count]))
        {
            CharacterEscaper.WriteCodeUnit(text[count], destination.Slice(count * Length, Length));
            count++;
        }

        return count;
    }

    // The digits of four characters and of the next four.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (Vector128<byte> First, Vector128<byte> Second) ToDigits(Vector128<ushort> units)
    {
        // In each character, the values of digits 1 and 3 in its two bytes, and those of digits 2 and 4.
        Vector128<byte> odd = ((units >> 12) | (units << 4 & Vector128.Create((ushort)0x0F00))).AsByte();
        Vector128<byte> even = ((units >> 8 & Vector128.Create((ushort)0x000F)) | (units << 8 & Vector128.Create((ushort)0x0F00))).AsByte();
        Vector128<byte> digits = Vector128.Create("0123456789ABCDEF"u8);
        odd = Vector128.ShuffleNative(digits, odd);
        even = Vector128.ShuffleNative(digits, even);

        // Each digit of odd is followed by the one of even.
        (Vector128<ushort> oddLow, Vector128<ushort> oddHigh) = Vector128.Widen(odd);
        (Vector128<ushort> evenLow, Vector128<ushort> evenHigh) = Vector128.Widen(even);
        return ((oddLow | evenLow << 8).AsByte(), (oddHigh | evenHigh << 8).AsByte());
    }

    // Writes 28 bytes, of which 24 count.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteFour(Vector128<byte> digits, ref byte target)
    {
        Vector128<byte> starts = Vector128.Create(
            (byte)'\\', (byte)'u', 0, 0, 0, 0, (byte)'\\', (byte)'u', 0, 0, 0, 0, 0, 0, 0, 0);
        const byte None = 128;
        Vector128<byte> first = Vector128.Shuffle(
            digits, Vector128.Create(None, None, 0, 1, 2, 3, None, None, 4, 5, 6, 7, None, None, None, None));
        Vector128<byte> second = Vector128.Shuffle(
            digits, Vector128.Create(None, None, 8, 9, 10, 11, None, None, 12, 13, 14, 15, None, None, None, None));
        (first | starts).StoreUnsafe(ref target);
        (second | starts).StoreUnsafe(ref target, 2 * Length);
    }
}
