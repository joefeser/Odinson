using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Odinson.Reading;

// Turns bytes that are known to be ASCII into characters in one pass, sixteen at a time where there are as many.
internal static class AsciiText
{
    // The destination is as long as bytes.
    public static void Widen(ReadOnlySpan<byte> bytes, Span<char> destination)
    {
        int length = Math.Min(bytes.Length, destination.Length);
        ref byte source = ref MemoryMarshal.GetReference(bytes);
        ref ushort target = ref Unsafe.As<char, ushort>(ref MemoryMarshal.GetReference(destination));
        if (length >= Vector128<byte>.Count)
        {
            // The last sixteen may overlap those before.
            int last = length - Vector128<byte>.Count;
            for (int i = 0; ; i = Math.Min(i + Vector128<byte>.Count, last))
            {
                (Vector128<ushort> lower, Vector128<ushort> upper) = Vector128.Widen(Vector128.LoadUnsafe(ref source, (nuint)i));
                lower.StoreUnsafe(ref target, (nuint)i);
                upper.StoreUnsafe(ref target, (nuint)(i + Vector128<ushort>.Count));
                if (i == last)
                    return;
            }
        }

        if (length >= sizeof(ulong))
        {
            int second = length - sizeof(ulong);
            Vector128.WidenLower(Vector128.CreateScalarUnsafe(Unsafe.ReadUnaligned<ulong>(ref source)).AsByte()).StoreUnsafe(ref target);
            Vector128.WidenLower(Vector128.CreateScalarUnsafe(Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref source, second))).AsByte())
                .StoreUnsafe(ref target, (nuint)second);
            return;
        }

        for (int i = 0; i < length; i++)
            destination[i] = (char)bytes[i];
    }
}
