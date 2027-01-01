using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

namespace Odinson.Reading;

// What 64 bytes of a document are: one bit for each byte, the first one in the lowest.
internal readonly struct ByteBlock
{
    public const int Length = 64;

    private ByteBlock(ulong quotes, ulong backslashes, ulong controls, ulong marks, ulong spaces)
    {
        Quotes = quotes;
        Backslashes = backslashes;
        Controls = controls;
        Marks = marks;
        Spaces = spaces;
    }

    public ulong Quotes { get; }

    public ulong Backslashes { get; }

    // All bytes below the space.
    public ulong Controls { get; }

    // Braces, brackets, commas and colons.
    public ulong Marks { get; }

    public ulong Spaces { get; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ByteBlock Read(ref byte source)
    {
        if (Avx2.IsSupported)
            return ReadByTwo(Vector256.LoadUnsafe(ref source), Vector256.LoadUnsafe(ref source, 32));
        return ReadByFour(Vector128.LoadUnsafe(ref source), Vector128.LoadUnsafe(ref source, 16), Vector128.LoadUnsafe(ref source, 32), Vector128.LoadUnsafe(ref source, 48));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ByteBlock ReadByTwo(Vector256<byte> a, Vector256<byte> b)
    {
        Vector256<byte> quote = Vector256.Create((byte)'"'), backslash = Vector256.Create((byte)'\\'), last = Vector256.Create((byte)31);

        // A comma's low half finds the comma and so on. Bit 5 set makes each bracket the brace above it.
        // Two control characters count as marks here too. They are no token's start, so they end a walk all the same.
        Vector256<byte> marks = Vector256.Create(Vector128.Create(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, (byte)':', (byte)'{', (byte)',', (byte)'}', 0, 0));
        Vector256<byte> spaces = Vector256.Create(Vector128.Create((byte)' ', 0, 0, 0, 0, 0, 0, 0, 0, (byte)'\t', (byte)'\n', 0, 0, (byte)'\r', 0, 0));
        Vector256<byte> bit = Vector256.Create((byte)32);
        return new ByteBlock(
            Join(Vector256.Equals(a, quote), Vector256.Equals(b, quote)),
            Join(Vector256.Equals(a, backslash), Vector256.Equals(b, backslash)),
            Join(Vector256.Equals(Vector256.Min(a, last), a), Vector256.Equals(Vector256.Min(b, last), b)),
            Join(Vector256.Equals(Avx2.Shuffle(marks, a), a | bit), Vector256.Equals(Avx2.Shuffle(marks, b), b | bit)),
            Join(Vector256.Equals(Avx2.Shuffle(spaces, a), a), Vector256.Equals(Avx2.Shuffle(spaces, b), b)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Join(Vector256<byte> a, Vector256<byte> b) => a.ExtractMostSignificantBits() | (ulong)b.ExtractMostSignificantBits() << 32;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ByteBlock ReadByFour(Vector128<byte> a, Vector128<byte> b, Vector128<byte> c, Vector128<byte> d)
    {
        Vector128<byte> quote = Vector128.Create((byte)'"'), backslash = Vector128.Create((byte)'\\'), space = Vector128.Create((byte)' ');
        Vector128<byte> wa = Kind(a), wb = Kind(b), wc = Kind(c), wd = Kind(d);
        Vector128<byte> mark = Vector128.Create((byte)7), white = Vector128.Create((byte)24);
        return new ByteBlock(
            Join(Vector128.Equals(a, quote), Vector128.Equals(b, quote), Vector128.Equals(c, quote), Vector128.Equals(d, quote)),
            Join(Vector128.Equals(a, backslash), Vector128.Equals(b, backslash), Vector128.Equals(c, backslash), Vector128.Equals(d, backslash)),
            Join(Vector128.LessThan(a, space), Vector128.LessThan(b, space), Vector128.LessThan(c, space), Vector128.LessThan(d, space)),
            Join(Has(wa, mark), Has(wb, mark), Has(wc, mark), Has(wd, mark)),
            Join(Has(wa, white), Has(wb, white), Has(wc, white), Has(wd, white)));
    }

    // Each half of a byte names groups: 1 the comma, 2 the colon, 4 braces and brackets, 8 the tab and line ends, 16 the space.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<byte> Kind(Vector128<byte> bytes)
    {
        Vector128<byte> low = Vector128.Create((byte)16, 0, 0, 0, 0, 0, 0, 0, 0, 8, 10, 4, 1, 12, 0, 0);
        Vector128<byte> high = Vector128.Create((byte)8, 0, 17, 2, 0, 4, 0, 4, 0, 0, 0, 0, 0, 0, 0, 0);
        return Vector128.ShuffleNative(low, bytes & Vector128.Create((byte)15)) & Vector128.ShuffleNative(high, (bytes.AsUInt16() >> 4).AsByte() & Vector128.Create((byte)15));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<byte> Has(Vector128<byte> kinds, Vector128<byte> kind) => ~Vector128.Equals(kinds & kind, Vector128<byte>.Zero);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Join(Vector128<byte> a, Vector128<byte> b, Vector128<byte> c, Vector128<byte> d)
    {
        if (!AdvSimd.Arm64.IsSupported)
            return a.ExtractMostSignificantBits() | (ulong)b.ExtractMostSignificantBits() << 16 | (ulong)c.ExtractMostSignificantBits() << 32 | (ulong)d.ExtractMostSignificantBits() << 48;
        Vector128<byte> bits = Vector128.Create(0x8040201008040201).AsByte();
        Vector128<byte> first = AdvSimd.Arm64.AddPairwise(a & bits, b & bits), second = AdvSimd.Arm64.AddPairwise(c & bits, d & bits);
        first = AdvSimd.Arm64.AddPairwise(first, second);
        return AdvSimd.Arm64.AddPairwise(first, first).AsUInt64().ToScalar();
    }
}
