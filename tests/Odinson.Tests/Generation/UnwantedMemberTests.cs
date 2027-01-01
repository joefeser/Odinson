using System.Text;

namespace Odinson.Tests.Generation;

// The reader goes from one wanted member to the next in large steps. It must arrive at the same members as the reference, and
// see every error on its way.
public sealed class UnwantedMemberTests
{
    private static readonly string[] s_values =
    [
        "1", "-0.5e+3", "1234567890123", "true", "false", "null", "\"\"", "\"short\"", "\"a longer text, with {[:]} and \\\"id\\\":7 in it\"", "\"日本語のテキスト\"", "\"\\u00e9\\\\\"",
        "{}", "[]", "[1,2,[3]]", """{"id":9,"text":"no"}""", """[{"id":9},{"text":"no","inner":{"id":8}}]""", """{"a":{"id":9,"b":[{"text":"no"}]},"text":"no"}""",
    ];

    private static readonly string[] s_names =
        ["a", "ia", "idx", "texts", "text ", "Text", "innes", "created", "a_name_that_is_longer_than_a_vector_of_bytes", "", "日本", "i\\u0064x", "te\\\"xt", "\\\\"];

    [Fact]
    public void WantedMembersAreFoundBetweenOthers()
    {
        var random = new Random(1);
        for (int i = 0; i < 20_000; i++)
            Judge.Read<Sought>(Write(random, random.Next(3), 0));
    }

    [Fact]
    public void AnyOtherByteAnywhereHasTheSameResult()
    {
        ReadOnlySpan<byte> bytes = [.. "\0\n\f\u001a \"\\,:{}[]0-x"u8, 128, 255];
        var random = new Random(2);
        for (int i = 0; i < 60; i++)
        {
            byte[] json = Encoding.UTF8.GetBytes(Write(random, i % 3, 1));
            for (int place = 0; place < json.Length; place++)
            {
                byte old = json[place];
                json[place] = bytes[random.Next(bytes.Length)];
                Judge.Read<Sought>(json);
                json[place] = old;
                Judge.Read<Sought>([.. json.AsSpan(0, place), .. json.AsSpan(place + 1)]);
                Judge.Read<Sought>([.. json.AsSpan(0, place), bytes[random.Next(bytes.Length)], .. json.AsSpan(place)]);
            }
        }
    }

    // form 0 has no spaces, 1 has one after each comma and colon, and 2 has lines.
    private static string Write(Random random, int form, int level)
    {
        string line = form == 2 ? "\n" + new string(' ', 2 * level + 2) : "", between = form == 1 ? ", " : ",", colon = form == 0 ? ":" : ": ";
        if (form == 2 && random.Next(4) == 0)
            colon = ":"; // As in the documents of many services.
        var members = new List<string>();
        for (int count = random.Next(9); count > 0; count--)
        {
            (string name, string value) = random.Next(8) switch
            {
                0 => ("id", random.Next(100_000).ToString()),
                1 => ("text", $"\"{new string('t', random.Next(40))}\""),
                2 when level < 3 => ("inner", Write(random, form, level + 1)),
                _ => (s_names[random.Next(s_names.Length)], s_values[random.Next(s_values.Length)]),
            };
            members.Add($"{line}\"{name}\"{colon}{value}");
        }

        return members.Count == 0 ? "{}" : $"{{{string.Join(between, members)}{(form == 2 ? line[..^2] : "")}}}";
    }
}

[Json]
public partial class Sought
{
    public int id { get; set; }

    public string? text { get; set; }

    public Sought? inner { get; set; }
}
