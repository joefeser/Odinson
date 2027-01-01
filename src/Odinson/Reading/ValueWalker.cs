using System;
using System.Buffers.Binary;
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

    // The first look is short, because most values are. Each further one is twice as long, so at most half of all is in vain.
    private const int FirstBlocks = 1;
    private const int MostBlocks = 32;

    // Places are stored four at a time, and the last store may hold fewer.
    private const int Spare = 3;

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
    [SkipLocalsInit]
    public static int FindEnd(ReadOnlySpan<byte> json, int start, int maxLevels)
    {
        Span<ushort> places = stackalloc ushort[MostBlocks * ByteBlock.Length + Spare];
        ref byte first = ref MemoryMarshal.GetReference(json);
        var state = default(BlockState);
        ulong objects = 0;
        int levels = 0;
        Next next = Next.Value;
        for (int blocks = FirstBlocks; ; blocks = Math.Min(blocks * 2, MostBlocks))
        {
            int count = FindTokens(json, start, blocks, places, ref state);
            if (count < 0)
                return NotFound;
            ref byte part = ref Unsafe.Add(ref first, start);
            for (int i = 0; i < count; i++)
            {
                int place = places[i];
                byte token = Unsafe.Add(ref part, place);

                // Most tokens of an object come as a comma, a name, a colon and a value.
                if (next == Next.CommaOrEnd && token == ',' && (objects & 1) != 0 && i + 3 < count)
                {
                    if (Unsafe.Add(ref part, places[i + 1]) != '"' || Unsafe.Add(ref part, places[i + 2]) != ':')
                        return NotFound;
                    i += 3;
                    place = places[i];
                    token = Unsafe.Add(ref part, place);
                    next = Next.Value;
                }

                if (next <= Next.ValueOrEnd)
                {
                    if (token == '"')
                    {
                        next = Next.CommaOrEnd;
                        continue;
                    }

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
                        if (!IsScalar(json, start + place))
                            return NotFound;
                        next = Next.CommaOrEnd;
                        continue;
                    }

                    if (next != Next.ValueOrEnd)
                        return NotFound;
                }
                else if (next == Next.CommaOrEnd)
                {
                    bool isObject = (objects & 1) != 0;
                    if (token == ',')
                    {
                        next = isObject ? Next.Name : Next.Value;
                        continue;
                    }

                    if (token != (isObject ? '}' : ']'))
                        return NotFound;
                }
                else if (next == Next.Colon)
                {
                    if (token != ':')
                        return NotFound;
                    next = Next.Value;
                    continue;
                }
                else
                {
                    if (token == '"')
                    {
                        next = Next.Colon;
                        continue;
                    }

                    if (token != '}' || next == Next.Name)
                        return NotFound;
                }

                // An object or array ends here.
                objects >>= 1;
                if (--levels == 0)
                    return start + place + 1;
                next = Next.CommaOrEnd;
            }

            // Compared before the step: a document may be so long that the sum is no int.
            if (json.Length - start <= blocks * ByteBlock.Length)
                return NotFound;
            start += blocks * ByteBlock.Length;
        }
    }

    // What one block hands on to the next.
    private struct BlockState
    {
        // One bit: the next block's first byte stands after a backslash.
        public ulong IsNextEscaped;

        // All bits: the next block begins inside a string.
        public ulong InString;

        // One bit: the block ended inside a number or word.
        public ulong WasScalar;
    }

    // Puts the places of the tokens in some blocks, counted from start, into places: braces, brackets, commas, colons, the
    // quote that opens a string, and the first byte of anything else. The result is their number, or less than 0 if a string
    // holds what it may not.
    private static int FindTokens(ReadOnlySpan<byte> json, int start, int blocks, Span<ushort> places, ref BlockState state)
    {
        ref byte part = ref Unsafe.Add(ref MemoryMarshal.GetReference(json), start);
        ref ushort target = ref MemoryMarshal.GetReference(places);
        int length = json.Length - start, count = 0;
        ulong isNextEscaped = state.IsNextEscaped, inString = state.InString, wasScalar = state.WasScalar;
        for (int place = 0; place < blocks * ByteBlock.Length && place < length; place += ByteBlock.Length)
        {
            ByteBlock block = length - place >= ByteBlock.Length ? ByteBlock.Read(ref Unsafe.Add(ref part, place)) : ReadLast(json[(start + place)..]);
            ulong escaped = FindEscaped(block.Backslashes, ref isNextEscaped);
            ulong quotes = block.Quotes & ~escaped;

            // From each opening quote up to before the closing one.
            ulong strings = Toggle(quotes) ^ inString;
            inString = (ulong)((long)strings >> 63);
            if ((block.Controls & strings) != 0 || ((escaped & strings) != 0 && !AreEscapes(json, start + place, escaped & strings)))
                return NotFound;

            ulong scalars = ~(block.Marks | block.Spaces | quotes | strings);
            ulong tokens = (block.Marks & ~strings) | (quotes & strings) | (scalars & ~(scalars << 1 | wasScalar));
            wasScalar = scalars >> 63;
            int end = count + BitOperations.PopCount(tokens);
            for (; count < end; count += Spare + 1)
            {
                Unsafe.Add(ref target, count) = (ushort)(place + BitOperations.TrailingZeroCount(tokens));
                tokens &= tokens - 1;
                Unsafe.Add(ref target, count + 1) = (ushort)(place + BitOperations.TrailingZeroCount(tokens));
                tokens &= tokens - 1;
                Unsafe.Add(ref target, count + 2) = (ushort)(place + BitOperations.TrailingZeroCount(tokens));
                tokens &= tokens - 1;
                Unsafe.Add(ref target, count + 3) = (ushort)(place + BitOperations.TrailingZeroCount(tokens));
                tokens &= tokens - 1;
            }

            count = end;
        }

        state.IsNextEscaped = isNextEscaped;
        state.InString = inString;
        state.WasScalar = wasScalar;
        return count;
    }

    // Fewer than 64 bytes, with spaces after them.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ByteBlock ReadLast(ReadOnlySpan<byte> rest)
    {
        Span<byte> bytes = stackalloc byte[ByteBlock.Length];
        bytes.Fill((byte)' ');
        rest.CopyTo(bytes);
        return ByteBlock.Read(ref MemoryMarshal.GetReference(bytes));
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

    // The length of a word or of up to seven digits, if a value may end after it. Otherwise 0, which means nothing yet.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int MeasureShort(ReadOnlySpan<byte> json, int position)
    {
        if (json.Length - position <= sizeof(ulong))
            return 0;
        ulong characters = Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref MemoryMarshal.GetReference(json), position));
        if (!BitConverter.IsLittleEndian)
            characters = BinaryPrimitives.ReverseEndianness(characters);
        int length = (uint)characters switch
        {
            0x65757274 => 4, // true
            0x6C6C756E => 4, // null
            0x736C6166 => (byte)(characters >> 32) == 'e' ? 5 : 0, // false
            _ => IntegerParser.CountDigits(characters),
        };
        return length is > 0 and < sizeof(ulong) && IsEnd((byte)(characters >> 8 * length)) && (length == 1 || (byte)characters != '0') ? length : 0;
    }

    // A number, true, false or null that ends where a value may end.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsScalar(ReadOnlySpan<byte> json, int position) => MeasureShort(json, position) != 0 || IsAnyScalar(json, position);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAnyScalar(ReadOnlySpan<byte> json, int position)
    {
        ReadOnlySpan<byte> rest = json[position..];
        int length = rest[0] switch
        {
            (byte)'t' => rest.StartsWith("true"u8) ? 4 : 0,
            (byte)'f' => rest.StartsWith("false"u8) ? 5 : 0,
            (byte)'n' => rest.StartsWith("null"u8) ? 4 : 0,
            _ => NumberScanner.Measure(rest),
        };
        return length != 0 && length < rest.Length && IsEnd(rest[length]);
    }

    private static bool IsEnd(byte next) => next is (byte)',' or (byte)'}' or (byte)']' or (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t';
}
