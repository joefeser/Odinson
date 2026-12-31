using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Odinson.Writing;

// Copies the characters that a string may hold as they are, eight at a time where there are as many.
internal static class SafeText
{
    // Up to the first character that needs an escape or no longer fits. The result is their number.
    public static int Copy(ReadOnlySpan<char> text, Span<byte> destination)
    {
        int length = Math.Min(text.Length, destination.Length);
        return length >= Vector128<ushort>.Count ? CopyLong(text[..length], destination[..length]) : CopyShort(text[..length], destination);
    }

    private static int CopyShort(ReadOnlySpan<char> text, Span<byte> destination)
    {
        int i = 0;
        while (i < text.Length && CharacterEscaper.IsSafe(text[i]))
        {
            destination[i] = (byte)text[i];
            i++;
        }

        return i;
    }

    // The last eight characters may overlap those before.
    private static int CopyLong(ReadOnlySpan<char> text, Span<byte> destination)
    {
        ref ushort source = ref Unsafe.As<char, ushort>(ref MemoryMarshal.GetReference(text));
        ref byte target = ref MemoryMarshal.GetReference(destination);
        int last = text.Length - Vector128<ushort>.Count;
        int i = 0;
        while (true)
        {
            Vector128<ushort> characters = Vector128.LoadUnsafe(ref source, (nuint)i);
            Vector128.Narrow(characters, characters).GetLower().StoreUnsafe(ref target, (nuint)i);
            uint unsafeOnes = FindUnsafe(characters);
            if (unsafeOnes != 0)
                return i + BitOperations.TrailingZeroCount(unsafeOnes);
            if (i == last)
                return text.Length;
            i = Math.Min(i + Vector128<ushort>.Count, last);
        }
    }

    // CharacterEscaper.IsSafe for eight characters: a bit for each that is not. Two characters that differ in one bit take
    // one comparison: & and ', < and >.
    private static uint FindUnsafe(Vector128<ushort> characters)
    {
        Vector128<ushort> outside = Vector128.GreaterThan(characters - Vector128.Create((ushort)' '), Vector128.Create((ushort)('~' - ' ')));
        Vector128<ushort> pairs = Vector128.Equals(characters & Vector128.Create((ushort)0xFFFE), Vector128.Create((ushort)'&')) |
            Vector128.Equals(characters | Vector128.Create((ushort)2), Vector128.Create((ushort)'>'));
        Vector128<ushort> single = Vector128.Equals(characters, Vector128.Create((ushort)'"')) | Vector128.Equals(characters, Vector128.Create((ushort)'+')) |
            Vector128.Equals(characters, Vector128.Create((ushort)'\\')) | Vector128.Equals(characters, Vector128.Create((ushort)'`'));

        // As bytes, because x64 has no instruction that takes the bits of wider elements.
        Vector128<ushort> found = outside | pairs | single;
        return Vector128.Narrow(found, Vector128<ushort>.Zero).ExtractMostSignificantBits();
    }
}
