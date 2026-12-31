using System.Text;
using System.Text.Json;

namespace Odinson.Tests.Reading;

public class DocumentReadingTests
{
    public static TheoryData<string> Suite =>
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "JsonTestSuite"), "*.json").Select(static path => Path.GetFileName(path)!).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Suite))]
    public void ACaseOfTheSuiteIsReadAsTheReferenceReadsIt(string file)
    {
        byte[] json = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "JsonTestSuite", file));
        AssertSame(json);

        // The suite's own verdict: y must be accepted and n must not.
        bool accepted = Reference.Run(json, Skip).Error is null;
        Assert.True(file[0] switch { 'y' => accepted, 'n' => !accepted, _ => true }, file);
    }

    [Fact]
    public void ARandomDocumentIsReadAsTheReferenceReadsIt()
    {
        for (int seed = 0; seed < 3000; seed++)
        {
            var random = new RandomDocument(seed);
            byte[] json = random.Write();
            AssertSame(json);
            for (int i = 0; i < 10; i++)
                AssertSame(random.Damage(json));
        }
    }

    [Fact]
    public void ADocumentCutOffAnywhereIsReadAsTheReferenceReadsIt()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            byte[] json = new RandomDocument(seed).Write();
            for (int length = 0; length < json.Length; length++)
                AssertSame(json.AsSpan(0, length));
        }
    }

    // Also with a byte that is none of the four, and with nothing after it.
    [Fact]
    public void WhiteSpaceOfAnyLengthIsReadAsTheReferenceReadsIt()
    {
        foreach (string lineEnd in (string[])["", "\n", "\r\n", "\n\n", "\t", "\n\t", " \n"])
        {
            for (int spaces = 0; spaces <= 20; spaces++)
            {
                foreach (string end in (string[])["", "\t", "\n", "\u0001", "\u000b", "\u00a0", "x"])
                {
                    string space = lineEnd + new string(' ', spaces) + end;
                    AssertSame(Encoding.UTF8.GetBytes($"{space}{{{space}\"a\"{space}:{space}[{space}1{space},{space}2{space}]{space}}}{space}"));
                    AssertSame(Encoding.UTF8.GetBytes($"[1,{space}"));
                }
            }
        }
    }

    [Theory]
    [InlineData(64, true)]
    [InlineData(65, false)]
    public void NestingIsLimited(int depth, bool accepted)
    {
        AssertDepth(string.Concat(Enumerable.Repeat("[", depth)) + new string(']', depth));
        AssertDepth(string.Concat(Enumerable.Repeat("{\"a\":", depth - 1)) + "{}" + new string('}', depth - 1));
        AssertDepth(string.Concat(Enumerable.Repeat("[", depth - 1)) + "{\"a\":1}" + new string(']', depth - 1));

        void AssertDepth(string text)
        {
            byte[] json = Encoding.UTF8.GetBytes(text);
            Assert.Equal(accepted, Reference.Run(json, Skip).Error is null);
            AssertSame(json);
        }
    }

    [Theory]
    [InlineData("[1,2,x]", "$[2]", 0, 5)]
    [InlineData("{\"a\":{\"b\":[{},{\"c\":1.}]}}", "$.a.b[1].c", 0, 19)]
    [InlineData("{\n \"a\": 1,\n \"b c\": x}", "$['b c']", 2, 8)]
    [InlineData("{\"\\u0061\":[[],[]],\"b\":\"\\x\"}", "$.b", 0, 23)]
    [InlineData("{\"a\":1} x", "$", 0, 8)]
    public void AnErrorSaysWhereItIs(string text, string path, long line, long column)
    {
        JsonException error = Reference.Run(Encoding.UTF8.GetBytes(text), Skip).Error!;

        Assert.Equal((path, line, column), (error.Path, error.LineNumber, error.BytePositionInLine));
        Assert.EndsWith($"Path: {path} | LineNumber: {line} | BytePositionInLine: {column}.", error.Message, StringComparison.Ordinal);
    }

    private static void AssertSame(ReadOnlySpan<byte> json)
    {
        string shown = Encoding.Latin1.GetString(json);
        (bool valid, string? text) = Expected(json);
        Assert.True(valid == Reference.Run(json, Skip).Error is null, $"skipping {shown}");
        Assert.Equal((shown, text), (shown, Reference.Run(json, DocumentText.Read).Value));
    }

    // Text is null if a string is invalid, which only reading it notices.
    private static (bool Valid, string? Text) Expected(ReadOnlySpan<byte> json)
    {
        try
        {
            JsonElement element = JsonSerializer.Deserialize<JsonElement>(json);
            try
            {
                return (true, DocumentText.Read(element));
            }
            catch (InvalidOperationException)
            {
                return (true, null);
            }
        }
        catch (JsonException)
        {
            return (false, null);
        }
    }

    private static bool Skip(ref JsonReader reader)
    {
        reader.Skip();
        return true;
    }
}
