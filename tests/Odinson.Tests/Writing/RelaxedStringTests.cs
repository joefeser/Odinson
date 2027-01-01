using System.Buffers;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Odinson.Tests.Writing;

// Strings of types with UseRelaxedEscaping, against System.Text.Json's UnsafeRelaxedJsonEscaping.
public class RelaxedStringTests
{
    private static readonly JsonSerializerOptions s_relaxed = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Characters are taken in groups of 16, so each of them stands at every place of a group, between ASCII and between
    // letters of three bytes. Halves of surrogate pairs are among them.
    [Theory]
    [InlineData('a')]
    [InlineData('\u3042')]
    [InlineData('\u00E9')]
    [InlineData('\n')]
    public void EveryCharacterIsWrittenAsTheReferenceWritesIt(char neighbor)
    {
        for (int first = 0; first <= char.MaxValue; first += 256)
        {
            foreach (int length in (int[])[7, 15, 17])
                AssertText(string.Concat(Enumerable.Range(first, 256).Select(character => $"{(char)character}{new string(neighbor, length - 1)}")));
        }
    }

    [Fact]
    public void EveryCharacterAloneIsWrittenAsTheReferenceWritesIt()
    {
        for (int character = 0; character <= char.MaxValue; character++)
            AssertText(((char)character).ToString());
    }

    [Fact]
    public void EverySurrogatePairIsWrittenAsTheReferenceWritesIt()
    {
        for (int first = 0x10000; first <= 0x10FFFF; first += 1024)
            AssertText(string.Concat(Enumerable.Range(first, 1024).Select(char.ConvertFromUtf32)));
    }

    [Fact]
    public void AMixIsWrittenAsTheReferenceWritesIt()
    {
        string[] pieces = ["a", "B", " ", "0", "\u3042", "\u6F22", "\uAC00", "\uFF01", "\u00E9", "\u0416", "\u2026", "\u3000", "\n", "\"", "\\", "\u0001", "\ud83d\ude00", "\ud83d", "\ude00", "<"];
        var random = new Random(1);
        for (int i = 0; i < 20_000; i++)
        {
            // Mostly few kinds in one text, as in real ones.
            int kinds = random.Next(1, pieces.Length + 1);
            string text = string.Concat(Enumerable.Range(0, random.Next(40)).Select(_ => pieces[random.Next(kinds)]));
            byte[] expected = JsonSerializer.SerializeToUtf8Bytes(text, s_relaxed);
            Assert.Equal(expected, Into(expected.Length, text));
            Assert.Equal(expected, Into(expected.Length + random.Next(160), text));
            Assert.Null(Into(random.Next(expected.Length), text));
            AssertText(text);
        }
    }

    // A long text asks for room several times. A surrogate pair may stand where one part ends.
    [Fact]
    public void ALongTextIsWrittenAsTheReferenceWritesIt()
    {
        foreach (string piece in (string[])["\ud83d\ude00", "\u3042", "\n", "\u0001", "a"])
        {
            for (int place = 4090; place <= 4100; place++)
                AssertText($"{new string('\u6F22', place)}{piece}{new string('a', 5000)}");
        }
    }

    private static void AssertText(string text)
    {
        byte[] expected = JsonSerializer.SerializeToUtf8Bytes(text, s_relaxed);
        var output = new ArrayBufferWriter<byte>();
        var exact = new ExactOutput();
        Write(output, text);
        Write(exact, text);

        Assert.Equal(expected, output.WrittenSpan);
        Assert.Equal(expected, exact.Written);
    }

    private static void Write(IBufferWriter<byte> output, string text)
    {
        var writer = new JsonWriter(output);
        writer.PutRelaxedString(text);
        writer.End();
    }

    // Null if the buffer is too small.
    private static byte[]? Into(int size, string text)
    {
        // What is behind the buffer must stay as it is.
        byte[] all = new byte[size + 64];
        all.AsSpan(size).Fill(0xAA);
        var writer = new JsonWriter(all.AsSpan(0, size));
        writer.PutRelaxedString(text);
        bool isWhole = writer.TryEnd(out int length);
        Assert.Equal(-1, all.AsSpan(size).IndexOfAnyExcept((byte)0xAA));
        return isWhole ? all[..length] : null;
    }
}
