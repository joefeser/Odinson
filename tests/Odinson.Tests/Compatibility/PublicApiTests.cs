namespace Odinson.Tests.Compatibility;

// A program is built once and may run with a later version of the library, for example because another package needs that one.
// It holds the code that was generated then. So a public member stays as it is, the hidden ones too.
public sealed class PublicApiTests
{
    [Fact]
    public void IsAsWrittenDown()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Compatibility");
        string[] expected = File.ReadAllLines(Path.Combine(folder, "PublicApi.txt"));
        string[] actual = PublicApi.Describe(typeof(JsonReader).Assembly);
        if (actual.SequenceEqual(expected))
            return;

        string now = Path.Combine(folder, "PublicApi.now.txt");
        File.WriteAllLines(now, actual);
        Assert.Fail($"""
            The public API of Odinson.dll has changed.

            Gone or changed. Programs that were built before may break, so this needs a new major version:
            {Lines(expected.Except(actual))}

            New. This needs a new minor version:
            {Lines(actual.Except(expected))}

            If it is meant to be so, copy
              {now}
            over tests/Odinson.Tests/Compatibility/PublicApi.txt.
            """);
    }

    private static string Lines(IEnumerable<string> lines) => string.Join('\n', lines.DefaultIfEmpty("  (nothing)"));
}
