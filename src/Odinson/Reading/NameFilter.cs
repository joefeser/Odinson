using System;

namespace Odinson.Reading;

// Which names a type may want, in 64 bits: one for each of its names, by length and first byte. The generator writes the filter
// and the walker asks it. A name that is not wanted passes now and then, and is then compared as any other.
internal static class NameFilter
{
    // Of 64, so the low bits of both count.
    private const int LengthFactor = 45;

    public static ulong Add(ulong filter, ReadOnlySpan<byte> name) => filter | 1UL << Place(name.Length, FirstOf(name));

    public static bool MayHold(ulong filter, ReadOnlySpan<byte> name) => MayHold(filter, name.Length, FirstOf(name));

    public static bool MayHold(ulong filter, int length, byte first) => (filter >> Place(length, first) & 1) != 0;

    // An empty name has its closing quote there.
    private static byte FirstOf(ReadOnlySpan<byte> name) => name.IsEmpty ? (byte)'"' : name[0];

    private static int Place(int length, byte first) => (first + length * LengthFactor) & 63;
}
