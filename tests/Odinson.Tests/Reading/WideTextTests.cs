using System.Text;
using System.Text.Unicode;
using Odinson.Reading;

namespace Odinson.Tests.Reading;

// Text outside ASCII is decoded with vectors. .NET's own decoder says what the result must be.
public sealed class WideTextTests
{
    // The first and last character of each length, the neighbors of the surrogates, and ordinary text.
    private static readonly string[] s_pieces =
    [
        "a", "~", "ascii and more", "sixteen letters!", "\u0080", "é", "\u07FF", "\u0800", "\u0FFF", "\u1000", "日", "本語", "こんにちは世界", "、", "\uD7FF", "\uE000", "\uFFFD", "\uFFFF",
        "\U00010000", "😀", "\U0010FFFF",
    ];

    private static readonly byte[][] s_wrong =
    [
        [0x80], [0xBF], [0xC0, 0x80], [0xC1, 0xBF], [0xC3], [0xE0, 0x80, 0x80], [0xE0, 0x9F, 0xBF], [0xED, 0xA0, 0x80], [0xED, 0xBF, 0xBF], [0xE6, 0x97], [0xE6], [0xE6, 0x97, 0x41], [0xE6, 0x41, 0xA5],
        [0xF0, 0x80, 0x80, 0x80], [0xF0, 0x9F, 0x98], [0xF4, 0x90, 0x80, 0x80], [0xF5, 0x80, 0x80, 0x80], [0xFF],
    ];

    [Fact]
    public void EveryCharacterOfThreeBytesIsDecodedInEveryPlace()
    {
        for (int first = 0x0800; first <= 0xFFFF; first++)
        {
            if (char.IsSurrogate((char)first))
                continue;
            string text = new('あ', 8);
            int place = first % 5;
            AssertSame(Encoding.UTF8.GetBytes(text[..place] + (char)first + text[place..]));
        }
    }

    [Fact]
    public void AnyMixtureIsDecodedAsDotNetDoes()
    {
        var random = new Random(445);
        for (int i = 0; i < 40_000; i++)
        {
            var bytes = new List<byte>();
            int wrongAt = i % 3 == 0 ? random.Next(12) : -1;
            for (int count = 0; count < 12; count++)
                bytes.AddRange(count == wrongAt ? s_wrong[random.Next(s_wrong.Length)] : Encoding.UTF8.GetBytes(s_pieces[random.Next(s_pieces.Length)]));
            AssertSame([.. bytes]);
        }
    }

    [Fact]
    public void WhatIsWrongIsFoundInEveryPlace()
    {
        foreach (byte[] wrong in s_wrong)
        {
            for (int before = 0; before < 40; before++)
            {
                foreach (string filling in (string[])["日", "x", "é"])
                {
                    byte[] json = [.. Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat(filling, before))), .. wrong, .. Encoding.UTF8.GetBytes(new string('本', 12))];
                    AssertSame(json);
                    Assert.False(TextDecoder.TryDecode(json, new char[json.Length], out _));
                }
            }
        }
    }

    [Fact]
    public void EscapesBetweenCharactersAreRead()
    {
        for (int before = 0; before < 24; before++)
        {
            string text = new string('日', before) + "\\n" + new string('本', 24 - before) + "\\uD83D\\uDE00é\\\\";
            byte[] raw = Encoding.UTF8.GetBytes(text);
            var decoded = new char[raw.Length];
            Assert.True(TextDecoder.TryDecode(raw, decoded, out int length));
            Assert.Equal(new string('日', before) + "\n" + new string('本', 24 - before) + "😀é\\", new string(decoded, 0, length));
        }
    }

    // The destination is exactly as long as the bytes, and nothing after it may change.
    private static void AssertSame(byte[] utf8)
    {
        var expected = new char[utf8.Length];
        bool isRight = Utf8.ToUtf16(utf8, expected, out _, out int expectedLength, replaceInvalidSequences: false) == System.Buffers.OperationStatus.Done;
        var decoded = new char[utf8.Length + 16];
        Array.Fill(decoded, '\u5555', utf8.Length, 16);
        Assert.Equal(isRight, TextDecoder.TryDecode(utf8, decoded.AsSpan(0, utf8.Length), out int length));
        Assert.True(decoded.AsSpan(utf8.Length).IndexOfAnyExcept('\u5555') < 0);
        if (isRight)
            Assert.Equal(new string(expected, 0, expectedLength), new string(decoded, 0, length));
    }
}
