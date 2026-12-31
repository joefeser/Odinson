using System;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Odinson.Writing;

namespace Odinson.Generator.Emission;

// JSON text as C# literals of UTF-8 bytes.
internal static class Literals
{
    public static string Utf8(string text) => $"{SymbolDisplay.FormatLiteral(text, quote: true)}u8";

    // The name in quotes with its colon.
    public static string Quote(string name) => $"\"{Escape(name)}\":";

    // The text as the writer escapes strings.
    public static string Escape(string text)
    {
        var json = new StringBuilder();
        Span<byte> escape = stackalloc byte[CharacterEscaper.MaxLength];
        ReadOnlySpan<char> rest = text.AsSpan();
        while (!rest.IsEmpty)
        {
            if (CharacterEscaper.IsSafe(rest[0]))
            {
                json.Append(rest[0]);
                rest = rest.Slice(1);
                continue;
            }

            int read = CharacterEscaper.Escape(rest, escape, out int length);
            foreach (byte letter in escape.Slice(0, length))
                json.Append((char)letter);
            rest = rest.Slice(read);
        }

        return json.ToString();
    }
}
