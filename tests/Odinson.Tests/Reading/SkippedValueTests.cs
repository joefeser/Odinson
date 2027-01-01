using System.Text;

namespace Odinson.Tests.Reading;

// Objects and arrays that nobody reads are passed 64 bytes at a time. That must end where reading token by token ends, and
// find the same errors.
public sealed class SkippedValueTests
{
    private static readonly string[] s_documents =
    [
        "{}", "[]", "[[],{},[{}]]", """{"a":1,"b":[true,false,null],"c":{"d":"e"}}""",
        """{ "text" : "\"\\\/\b\f\n\r\t\u00e9\uD83D\uDE00" , "n" : [ -0 , 1.5e+10 , 12E-3 , 0.25 , 123456789012345678 ] }""",
        """["\\","\\\\","\\\"","a\\\\\"b",{"\\":"\\"},"{[,:]}","日本語 😀 é"]""",
        "[\n  {\n    \"name\": \"indented\",\r\n\t\"list\": [\n      1,\n      2\n    ]\n  }\n]",
        $$"""{"long":"{{new string('x', 130)}}","escapes":"{{string.Concat(Enumerable.Repeat("\\\\", 70))}}","spaces":{{new string(' ', 140)}}[{{new string('7', 90)}}]}""",
    ];

    [Fact]
    public void AValueEndsWhereItsTokensEndAtEveryAlignment()
    {
        foreach (string document in s_documents)
        {
            for (int before = 0; before <= 65; before++)
            {
                foreach (int after in (int[])[0, 1, 63, 64, 65])
                    AssertSame(Encoding.UTF8.GetBytes(new string(' ', before) + document + new string(' ', after)), isRight: true);
            }
        }
    }

    [Fact]
    public void ACutDocumentHasTheSameError()
    {
        foreach (string document in s_documents)
        {
            byte[] json = Encoding.UTF8.GetBytes(document);
            for (int length = 1; length < json.Length; length++)
                AssertSame(json.AsSpan(0, length), isRight: false);
        }
    }

    [Fact]
    public void AnyOtherByteAnywhereHasTheSameResult()
    {
        ReadOnlySpan<byte> bytes = [.. "\0\u0001\t\n\f\r\u001a\u001f \"\\,:{}[]0-+.eE1tfnulx/"u8, 127, 128, 0xC3, 255];
        foreach (string document in s_documents)
        {
            byte[] json = Encoding.UTF8.GetBytes(document);
            for (int place = 0; place < json.Length; place++)
            {
                byte old = json[place];
                foreach (byte other in bytes)
                {
                    json[place] = other;
                    AssertSame(json);
                }

                json[place] = old;
            }
        }
    }

    [Fact]
    public void ManyDamagedDocumentsHaveTheSameResult()
    {
        var random = new Random(2027);
        string[] pieces = ["{", "}", "[", "]", ",", ":", "\"a\"", "\"\\\\\"", "\"\\u0041\"", "\"", "\\", " ", "\n", "1", "-2.5e3", "0", "true", "false", "null", "\"k\":", ",\"k\":1", "[1,2]", "{\"a\":{}}", new string(' ', 61)];
        for (int i = 0; i < 60_000; i++)
        {
            var text = new StringBuilder(i % 2 == 0 ? "{" : "[");
            for (int count = random.Next(24); count > 0; count--)
                text.Append(pieces[random.Next(pieces.Length)]);
            AssertSame(Encoding.UTF8.GetBytes(text.Append(i % 2 == 0 ? '}' : ']').ToString()));
        }
    }

    // The walker looks at 64 bytes first, then at twice as many each time, up to 2,048. Every kind of token gets to every place
    // around each of these borders.
    [Fact]
    public void TokensAcrossTheBordersOfEachLookHaveTheSameResult()
    {
        const string tokens = """{"k\\":"\"\u00e9\\","n":[-12.5e+3,1234567,true,false,null,{}],"s":"日本"}""";
        foreach (int border in (int[])[64, 192, 448, 960, 1984, 4032, 6080, 8128])
        {
            for (int before = border - tokens.Length - 8; before <= border + 2; before++)
            {
                if (before < 6)
                    continue;
                foreach (string filling in (string[])[new string(' ', before - 1), $"\"{new string('x', before - 4)}\",", $"[{string.Concat(Enumerable.Repeat("1,", (before - 5) / 2))}1],"])
                {
                    byte[] json = Encoding.UTF8.GetBytes($"[{filling}{tokens}]");
                    AssertSame(json, isRight: true);
                    AssertSame(json.AsSpan(0, json.Length - 1), isRight: false);
                    json[^2] = (byte)']';
                    AssertSame(json, isRight: false);
                }
            }
        }
    }

    [Fact]
    public void TheDepthLimitIsTheSame()
    {
        foreach (int levels in (int[])[63, 64, 65, 66, 200])
        {
            AssertSame(Encoding.UTF8.GetBytes(new string('[', levels) + new string(']', levels)), levels <= 64);
            AssertSame(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("{\"a\":", levels)) + "1" + new string('}', levels)), levels <= 64);
            AssertSame(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("{\"a\":[", levels / 2)) + string.Concat(Enumerable.Repeat("]}", levels / 2))), levels / 2 * 2 <= 64);
        }
    }

    private static void AssertSame(ReadOnlySpan<byte> json, bool? isRight = null)
    {
        var expected = new JsonReader(json);
        expected.SkipByTokens();
        var skipped = new JsonReader(json);
        skipped.Skip();
        int expectedEnd = expected.Failed ? -1 : expected.Position, end = skipped.Failed ? -1 : skipped.Position;
        if (expected.Error != skipped.Error || expected.ErrorPosition != skipped.ErrorPosition || expectedEnd != end)
            Assert.Fail($"{expected.Error} at {expected.ErrorPosition}, end {expectedEnd}; skipped {skipped.Error} at {skipped.ErrorPosition}, end {end}: {Encoding.UTF8.GetString(json)}");
        if (isRight is bool right)
            Assert.Equal(right, !skipped.Failed);

        // In a document without errors the walker must have found the end by itself: otherwise nothing would be faster. An error
        // after the value but near it can send it back.
        expected.ExpectEnd();
        int start = json.IndexOfAnyExcept(" \n"u8);
        if (!expected.Failed && start >= 0 && json[start] is (byte)'{' or (byte)'[')
            Assert.Equal(expectedEnd, Odinson.Reading.ValueWalker.FindEnd(json, start, 64));
    }
}
