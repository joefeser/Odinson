using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Text.Unicode;
using Odinson.Documents;

namespace Odinson.Reading;

// Turns the bytes between a string's quotes into text. The scanner has already checked the escapes' form.
internal static class TextDecoder
{
    private const int StackLimit = 256;

    // False if the bytes are not valid UTF-8 or an escape is half of a surrogate pair.
    [SkipLocalsInit] // Only the characters that TryDecode has written are read.
    public static bool TryGetString(ReadOnlySpan<byte> raw, TextTraits traits, out string text)
    {
        if (traits == TextTraits.None)
        {
            // It is ASCII, which the scanner has seen, so there is nothing to check or to count.
            // The string is new, so nobody has seen it before it is filled. The empty one is shared, but then nothing is written.
            text = new string('\0', raw.Length);
            AsciiText.Widen(raw, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(text.AsSpan()), raw.Length));
            return true;
        }

        char[]? rented = null;
        Span<char> buffer = raw.Length <= StackLimit
            ? stackalloc char[StackLimit]
            : rented = ArrayPool<char>.Shared.Rent(raw.Length);
        bool valid = TryDecode(raw, buffer, out int length);
        text = valid ? new string(buffer[..length]) : string.Empty;
        if (rented is not null)
            SharedBuffer.Return(rented, raw.Length); // The decoder also writes some after the end.
        return valid;
    }

    // The bytes as they stand, with U+FFFD in place of what is not UTF-8.
    public static string GetValidString(ReadOnlySpan<byte> utf8)
    {
        var characters = new char[utf8.Length];
        Utf8.ToUtf16(utf8, characters, out _, out int length);
        return new string(characters, 0, length);
    }

    // Text never has more code units than its bytes, so a destination as long as raw always suffices.
    public static bool TryDecode(ReadOnlySpan<byte> raw, Span<char> destination, out int length)
    {
        length = 0;
        while (true)
        {
            // ARM64 is faster with .NET's own decoder, and WebAssembly smaller.
            if (Sse2.IsSupported && raw.Length >= WideText.Step)
            {
                raw = raw[WideText.Decode(raw, destination[length..], out int ready)..];
                length += ready;
            }

            // What is left is short, begins with an escape or is wrong.
            int escape = raw.IndexOf((byte)'\\');
            ReadOnlySpan<byte> plain = escape < 0 ? raw : raw[..escape];
            OperationStatus status = Utf8.ToUtf16(plain, destination[length..], out _, out int written, replaceInvalidSequences: false);
            length += written;
            if (status != OperationStatus.Done)
                return false;
            if (escape < 0)
                return true;

            raw = raw[escape..];
            int read = ReadScalar(raw, destination[length..], out int units);
            if (read == 0)
                return false;
            length += units;
            raw = raw[read..];
        }
    }

    // A name that holds escapes, as the bytes it stands for. False as for TryGetString.
    public static bool TryUnescape(ReadOnlySpan<byte> raw, out ReadOnlySpan<byte> name)
    {
        byte[] bytes = new byte[raw.Length];
        bool valid = TryUnescape(raw, bytes, out int length);
        name = valid ? bytes.AsSpan(0, length) : default;
        return valid;
    }

    // The same into a destination as long as raw.
    public static bool TryUnescape(ReadOnlySpan<byte> raw, Span<byte> destination, out int length)
    {
        Span<char> units = stackalloc char[2];
        length = 0;
        while (true)
        {
            int escape = raw.IndexOf((byte)'\\');
            ReadOnlySpan<byte> plain = escape < 0 ? raw : raw[..escape];
            plain.CopyTo(destination[length..]);
            length += plain.Length;
            if (escape < 0)
                return true;

            raw = raw[escape..];
            int read = ReadScalar(raw, units, out int count);
            if (read == 0)
                return false;
            length += Encoding.UTF8.GetBytes(units[..count], destination[length..]);
            raw = raw[read..];
        }
    }

    // One escape, or the two of a surrogate pair. The result is the number of bytes read, or 0 for half of a pair.
    private static int ReadScalar(ReadOnlySpan<byte> raw, Span<char> units, out int count)
    {
        int read = EscapeReader.Read(raw, out char first);
        units[0] = first;
        count = 1;
        if (!char.IsSurrogate(first))
            return read;

        raw = raw[read..];
        if (raw.IsEmpty || raw[0] != '\\')
            return 0;
        int second = EscapeReader.Read(raw, out char low);
        if (!char.IsSurrogatePair(first, low))
            return 0;
        units[1] = low;
        count = 2;
        return read + second;
    }
}
