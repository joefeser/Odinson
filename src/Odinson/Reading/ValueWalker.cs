using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Odinson.Reading;

// Finds the end of an object or array that nobody wants, and checks all of it. It looks at 64 bytes at a time and then only
// at the tokens. Whatever it does not like it leaves to the reader, which knows the error and its place.
internal static class ValueWalker
{
    public const int NotFound = -1;

    private const ulong OddBits = 0xAAAAAAAAAAAAAAAA;

    private enum Next
    {
        Value,
        ValueOrEnd,
        Name,
        NameOrEnd,
        Colon,
        CommaOrEnd,
    }

    // start is where the object or array begins. The result is the index after its end, or NotFound.
    public static int FindEnd(ReadOnlySpan<byte> json, int start, int maxLevels)
    {
        ref byte first = ref MemoryMarshal.GetReference(json);
        Span<byte> tail = stackalloc byte[ByteBlock.Length];
        ulong objects = 0, isNextEscaped = 0, inString = 0, wasScalar = 0;
        int levels = 0;
        Next next = Next.Value;
        for (int place = start; place < json.Length; place += ByteBlock.Length)
        {
            ByteBlock block;
            if (json.Length - place >= ByteBlock.Length)
            {
                block = ByteBlock.Read(ref Unsafe.Add(ref first, place));
            }
            else
            {
                tail.Fill((byte)' ');
                json[place..].CopyTo(tail);
                block = ByteBlock.Read(ref MemoryMarshal.GetReference(tail));
            }

            ulong escaped = FindEscaped(block.Backslashes, ref isNextEscaped);
            ulong quotes = block.Quotes & ~escaped;

            // From each opening quote up to before the closing one.
            ulong strings = Toggle(quotes) ^ inString;
            inString = (ulong)((long)strings >> 63);
            if ((block.Controls & strings) != 0 || ((escaped & strings) != 0 && !AreEscapes(json, place, escaped & strings)))
                return NotFound;

            ulong scalars = ~(block.Marks | block.Spaces | quotes | strings);
            ulong tokens = (block.Marks & ~strings) | (quotes & strings) | (scalars & ~(scalars << 1 | wasScalar));
            wasScalar = scalars >> 63;
            for (; tokens != 0; tokens &= tokens - 1)
            {
                int position = place + BitOperations.TrailingZeroCount(tokens);
                byte token = Unsafe.Add(ref first, position);
                switch (next)
                {
                    case Next.Colon:
                        if (token != ':')
                            return NotFound;
                        next = Next.Value;
                        continue;
                    case Next.Name or Next.NameOrEnd:
                        if (token == '"')
                        {
                            next = Next.Colon;
                            continue;
                        }

                        if (token != '}' || next == Next.Name)
                            return NotFound;
                        break;
                    case Next.CommaOrEnd:
                        bool isObject = (objects & 1) != 0;
                        if (token == ',')
                        {
                            next = isObject ? Next.Name : Next.Value;
                            continue;
                        }

                        if (token != (isObject ? '}' : ']'))
                            return NotFound;
                        break;
                    default:
                        if (token is (byte)'{' or (byte)'[')
                        {
                            if (++levels > maxLevels)
                                return NotFound;
                            objects = objects << 1 | (token == '{' ? 1UL : 0);
                            next = token == '{' ? Next.NameOrEnd : Next.ValueOrEnd;
                            continue;
                        }

                        if (token != ']')
                        {
                            if (token != '"' && !IsScalar(json, position))
                                return NotFound;
                            next = Next.CommaOrEnd;
                            continue;
                        }

                        if (next != Next.ValueOrEnd)
                            return NotFound;
                        break;
                }

                // An object or array ends here.
                objects >>= 1;
                if (--levels == 0)
                    return position + 1;
                next = Next.CommaOrEnd;
            }
        }

        return NotFound;
    }

    // The characters that a backslash stands before. A row of backslashes escapes every second one.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong FindEscaped(ulong backslashes, ref ulong isNextEscaped)
    {
        if (backslashes == 0)
        {
            ulong before = isNextEscaped;
            isNextEscaped = 0;
            return before;
        }

        ulong starts = backslashes & ~isNextEscaped;
        ulong codes = ((starts << 1 | OddBits) - starts) ^ OddBits;
        ulong escaped = codes ^ (backslashes | isNextEscaped);
        isNextEscaped = (codes & backslashes) >> 63;
        return escaped;
    }

    // Each bit becomes the parity of all bits up to it.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Toggle(ulong bits)
    {
        if (Pclmulqdq.IsSupported)
            return Pclmulqdq.CarrylessMultiply(Vector128.CreateScalar(bits), Vector128<ulong>.AllBitsSet, 0).ToScalar();
        bits ^= bits << 1;
        bits ^= bits << 2;
        bits ^= bits << 4;
        bits ^= bits << 8;
        bits ^= bits << 16;
        return bits ^ bits << 32;
    }

    private static bool AreEscapes(ReadOnlySpan<byte> json, int place, ulong escaped)
    {
        for (; escaped != 0; escaped &= escaped - 1)
        {
            int position = place + BitOperations.TrailingZeroCount(escaped);
            if (EscapeReader.Read(json[(position - 1)..], out _) == 0)
                return false;
        }

        return true;
    }

    // A number, true, false or null that ends where a value may end.
    private static bool IsScalar(ReadOnlySpan<byte> json, int position)
    {
        ReadOnlySpan<byte> rest = json[position..];
        int length = rest[0] switch
        {
            (byte)'t' => rest.StartsWith("true"u8) ? 4 : 0,
            (byte)'f' => rest.StartsWith("false"u8) ? 5 : 0,
            (byte)'n' => rest.StartsWith("null"u8) ? 4 : 0,
            _ => NumberScanner.Measure(rest),
        };
        return length != 0 && length < rest.Length && rest[length] is (byte)',' or (byte)'}' or (byte)']' or (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t';
    }
}
