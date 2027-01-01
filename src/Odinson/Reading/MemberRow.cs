using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Odinson.Reading;

// Goes over members in a row that nobody wants, 64 bytes at a time. Where the next token stands comes from the bits of the
// quotes, and the bytes are read at fixed steps. So nothing has to wait for the search before it, which is what takes the time
// on a wide processor. Objects, arrays and whatever is unusual it leaves to the reader.
internal static class MemberRow
{
    private const int Length = 64;

    // So much may be read from where 64 bytes begin: a name can end with them, and a short number or white space comes after it.
    private const int Reach = Length + 32;

    // ARM64 looks for names with the walker, and other processors lack the instruction that finds the strings.
    public static bool IsSupported => Pclmulqdq.IsSupported;

    // position is where a value begins or, if isAfterValue, where one ends. It becomes the place of the value that belongs to the
    // found name. Without one, both say how far the row came.
    public static bool TryFindName(ReadOnlySpan<byte> json, ref int position, ref bool isAfterValue, ulong filter, out int nameStart, out int nameLength)
    {
        ref byte first = ref MemoryMarshal.GetReference(json);

        // Where the value that was last reached begins and ends, and the name after it. A 0 is still to be found.
        int value = position, end = isAfterValue ? position : 0, open = 0;
        bool isText = false;
        if (json.Length - position < Reach || (!isAfterValue && !TryStart(json, ref value, ref end, ref isText)))
            return Stop(ref position, ref isAfterValue, value, end, out nameStart, out nameLength);

        // All bits: the 64 bytes begin inside a string.
        ulong inString = 0;
        for (int place = value; json.Length - place >= Reach; place += Length)
        {
            ulong quotes = FindQuotes(ref Unsafe.Add(ref first, place));
            ulong strings = Pclmulqdq.CarrylessMultiply(Vector128.CreateScalar(quotes), Vector128<ulong>.AllBitsSet, 0).ToScalar() ^ inString;
            inString = (ulong)((long)strings >> 63);

            // Before the first of these, each quote is a string's end.
            ulong stops = FindStops(ref Unsafe.Add(ref first, place)) & strings;
            if (stops != 0)
                quotes &= stops ^ (stops - 1);
            while (quotes != 0)
            {
                int quote = place + BitOperations.TrailingZeroCount(quotes);
                quotes &= quotes - 1;
                if (isText)
                {
                    // The value's first quote, and then its last.
                    if (quote == value)
                        continue;
                    isText = false;
                    end = quote + 1;
                    continue;
                }

                if (open == 0)
                {
                    open = quote;
                    continue;
                }

                if (At(ref first, end) != ',' || At(ref first, quote + 1) != ':' || CountSpaces(ref Unsafe.Add(ref first, end + 1)) != open - end - 1)
                    return Stop(ref position, ref isAfterValue, value, end, out nameStart, out nameLength);
                value = quote + 2;
                end = 0;
                nameStart = open + 1;
                nameLength = quote - nameStart;
                open = 0;
                if (NameFilter.MayHold(filter, nameLength, At(ref first, nameStart)))
                {
                    position = value;
                    return true;
                }

                if (!TryStart(json, ref value, ref end, ref isText))
                    return Stop(ref position, ref isAfterValue, value, end, out nameStart, out nameLength);
            }

            if (stops != 0)
                break;
        }

        return Stop(ref position, ref isAfterValue, value, end, out nameStart, out nameLength);
    }

    // The reader goes on from the last value, or behind it if its end is known.
    private static bool Stop(ref int position, ref bool isAfterValue, int value, int end, out int nameStart, out int nameLength)
    {
        isAfterValue = end != 0;
        position = isAfterValue ? end : value;
        nameStart = nameLength = 0;
        return false;
    }

    // A string, or the end of a word or short number.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TryStart(ReadOnlySpan<byte> json, ref int value, ref int end, ref bool isText)
    {
        ref byte first = ref MemoryMarshal.GetReference(json);
        if (At(ref first, value) == ' ')
            value++;
        isText = At(ref first, value) == '"';
        if (isText)
            return true;
        int length = ValueWalker.MeasureShort(json, value);
        end = value + length;
        if (length != 0)
            return true;
        end = 0;
        return false;
    }

    // Up to 16.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CountSpaces(ref byte bytes)
    {
        Vector128<byte> all = Vector128.LoadUnsafe(ref bytes);
        Vector128<byte> spaces = Vector128.Create((byte)' ', 0, 0, 0, 0, 0, 0, 0, 0, (byte)'\t', (byte)'\n', 0, 0, (byte)'\r', 0, 0);
        return BitOperations.TrailingZeroCount(~Vector128.Equals(Vector128.ShuffleNative(spaces, all), all).ExtractMostSignificantBits());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte At(ref byte first, int position) => Unsafe.Add(ref first, position);

    // One bit for each of 64 bytes.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong FindQuotes(ref byte bytes)
    {
        if (Avx2.IsSupported)
        {
            Vector256<byte> quote = Vector256.Create((byte)'"');
            return Vector256.Equals(Vector256.LoadUnsafe(ref bytes), quote).ExtractMostSignificantBits() |
                (ulong)Vector256.Equals(Vector256.LoadUnsafe(ref bytes, 32), quote).ExtractMostSignificantBits() << 32;
        }

        return FindQuotes(ref bytes, 0) | FindQuotes(ref bytes, 16) | FindQuotes(ref bytes, 32) | FindQuotes(ref bytes, 48);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong FindQuotes(ref byte bytes, int place) =>
        (ulong)Vector128.Equals(Vector128.LoadUnsafe(ref bytes, (nuint)place), Vector128.Create((byte)'"')).ExtractMostSignificantBits() << place;

    // What is no plain text in a string: backslashes and control characters.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong FindStops(ref byte bytes)
    {
        if (Avx2.IsSupported)
        {
            return FindStops(Vector256.LoadUnsafe(ref bytes)).ExtractMostSignificantBits() |
                (ulong)FindStops(Vector256.LoadUnsafe(ref bytes, 32)).ExtractMostSignificantBits() << 32;
        }

        return FindStops(ref bytes, 0) | FindStops(ref bytes, 16) | FindStops(ref bytes, 32) | FindStops(ref bytes, 48);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector256<byte> FindStops(Vector256<byte> bytes) =>
        Vector256.Equals(bytes, Vector256.Create((byte)'\\')) | Vector256.Equals(Vector256.Min(bytes, Vector256.Create((byte)31)), bytes);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong FindStops(ref byte bytes, int place)
    {
        Vector128<byte> part = Vector128.LoadUnsafe(ref bytes, (nuint)place);
        Vector128<byte> stops = Vector128.Equals(part, Vector128.Create((byte)'\\')) | Vector128.Equals(Vector128.Min(part, Vector128.Create((byte)31)), part);
        return (ulong)stops.ExtractMostSignificantBits() << place;
    }
}
