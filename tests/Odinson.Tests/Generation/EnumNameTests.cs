using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Enums by name. System.Text.Json says what is right.
public sealed class EnumNameTests
{
    private static readonly string[] Texts =
    [
        "Red", "red", "RED", "sp cial", "SP CIAL", "Special", "reD", "Second", "Third", "None", "É", "é", "x\\\"<é", "Neg", "RG",
        "", " ", ",", "Red,Green", "Red , green", "Red,Red", "Red,", "Red, ", ",Red", "Red,,Green", "Red,Green,", "Red,Nope", "Nope,Red", "sp cial,Red", "SP CIAL,Red",
        " Red ", "\\tRed\\n", "\\u00a0Red\\u2003,\\u3000Green\\u00a0", "\\u0052ed", "Red\\u0000", "\\ud800Red", "Rad", "Re", "Redd", "\u017F", "s", "K", "\u212A",
        "0", "1", "-1", "+1", "01", " 1 ", "1.0", "1e0", "0x1", "1,Red", "Red,1", "1,", "--1", "++1", "+-1", "+", "-", "127", "128", "-128", "-129", "255", "256", "300",
        "2147483647", "2147483648", "-2147483648", "-2147483649", "9223372036854775807", "9223372036854775808", "-9223372036854775808", "18446744073709551615", "18446744073709551616",
    ];

    public static TheoryData<string> Values
    {
        get
        {
            var values = new TheoryData<string>();
            foreach (string text in Texts)
                values.Add($"\"{text}\"");
            foreach (string token in new[] { "0", "1", "-1", "300", "1.0", "1e0", "-129", "128", "18446744073709551615", "9223372036854775808", "true", "null", "[]", "{}", "\"Red", "Red", "" })
                values.Add(token);
            return values;
        }
    }

    [Theory]
    [MemberData(nameof(Values))]
    public void AValue(string json)
    {
        foreach (string member in new[] { "Plain", "Flags", "Mixed", "Bytes", "Signed", "Unsigned", "Aliases", "Letters", "Other", "Optional", "Status" })
            Judge.Read<EnumValues>($$"""{"{{member}}":{{json}}}""");
        Judge.Read<EnumValues>($$$"""{"Several":[{{{json}}},"Red"],"Table":{"a":{{{json}}}}}""");
    }

    [Theory]
    [MemberData(nameof(Values))]
    public void AKey(string json)
    {
        if (!json.StartsWith('"') || !json.EndsWith('"'))
            return;
        foreach (string member in new[] { "ByPlain", "ByFlags", "BySigned", "ByUnsigned", "ByUnmarked" })
            Judge.Read<EnumKeys>($$$"""{"{{{member}}}":{{{{json}}} :1}}""");
    }

    [Fact]
    public void EveryValueIsWrittenAsInTheReference()
    {
        for (int i = -20; i < 40; i++)
        {
            Judge.Write(new EnumValues
            {
                Plain = (Plain)i, Flags = (Flags)i, Mixed = (Mixed)i, Bytes = unchecked((Bytes)i), Signed = (Signed)i, Unsigned = unchecked((Unsigned)i),
                Aliases = (Aliases)i, Letters = (Letters)i, Other = (DayOfWeek)i, Optional = (Plain)i, Status = (HttpStatusCode)(i + 400),
                Several = [(Plain)i], Table = new() { ["a"] = (Flags)i },
            });
            Judge.Write(new EnumKeys
            {
                ByPlain = new() { [(Plain)i] = 1, [(Plain)(i + 1)] = 2 }, ByFlags = new() { [(Flags)i] = 1 }, BySigned = new() { [(Signed)i] = 1 },
                ByUnsigned = new() { [unchecked((Unsigned)i)] = 1 }, ByUnmarked = new Dictionary<DayOfWeek, int> { [(DayOfWeek)i] = 1 },
            });
        }

        Judge.Write(new EnumValues { Unsigned = Unsigned.Top, Mixed = Mixed.Neg | Mixed.Red });
        Judge.Write(new EnumValues { Unsigned = Unsigned.Top | Unsigned.Red });
    }

    // Two names for one value of an enum from a library: a build can't see which one comes first, so either may be written.
    [Fact]
    public void BothNamesOfAValueAreRead()
    {
        Judge.Read<EnumValues>("""{"Status":"MultipleChoices"}""");
        Judge.Read<EnumValues>("""{"Status":"Ambiguous"}""");
        string json = new EnumValues { Status = HttpStatusCode.Ambiguous }.ToJson();
        Assert.Equal(HttpStatusCode.Ambiguous, JsonSerializer.Deserialize<EnumValues>(json)!.Status);
    }

    [Fact]
    public void DamagedDocuments()
    {
        Judge.Everything(new EnumValues { Flags = Flags.RG | Flags.Special, Letters = Letters.É, Several = [Plain.Red, (Plain)99], Table = new() { ["a"] = Flags.Blue } });
        Judge.Everything(new EnumKeys { ByFlags = new() { [Flags.RG | Flags.Blue] = 1, [(Flags)64] = 2 } });
    }

    // The type's setting is what a converter in System.Text.Json's options is: it comes after a member's own converter and before
    // that of the enum.
    [Theory]
    [InlineData("""{"Day":"Monday","Perhaps":"tuesday","Days":["Friday",3],"ByDay":{"Sunday":"Saturday"},"Scale":"Low","Own":"#5","Marked":"Red"}""")]
    [InlineData("""{"Day":1,"Perhaps":null,"Days":[],"ByDay":{},"Scale":2,"Own":"#-1","Marked":4}""")]
    [InlineData("""{"Day":"Nope"}""")]
    [InlineData("""{"Scale":"x"}""")]
    [InlineData("""{"Own":"Sunday"}""")]
    public void AllEnumsOfATypeByName(string json)
    {
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        EnumsByName? expected = null, actual = null;
        Exception? theirs = Record.Exception(() => expected = JsonSerializer.Deserialize<EnumsByName>(json, options));
        Exception? ours = Record.Exception(() => actual = EnumsByName.FromJson(json));

        Assert.Equal(theirs is null, ours is null);
        if (expected is not null)
            Assert.Equal(JsonSerializer.Serialize(expected, options), actual!.ToJson());
    }

    [Theory]
    [InlineData("""{"Plain": "Nope"}""", 10)]
    [InlineData("""{"Plain": "Red,Nope"}""", 10)]
    public void AnErrorSaysWhereItIs(string json, long position)
    {
        var error = Assert.Throws<JsonException>(() => EnumValues.FromJson(json));
        Assert.Equal(("$.Plain", position), (error.Path, error.BytePositionInLine));
    }

    [Fact]
    public void AnUnknownKeyIsAnErrorWhereItStands()
    {
        var error = Assert.Throws<JsonException>(() => EnumKeys.FromJson("""{"ByPlain":{"Red":1,"Nope":2}}"""));
        Assert.Equal(20, error.BytePositionInLine);
    }
}

[JsonConverter(typeof(JsonStringEnumConverter<Plain>))]
public enum Plain
{
    Red = 1,
    Green = 2,
    Blue = 4,
    [JsonStringEnumMemberName("sp cial")]
    Special = 8,
    Rouge = 1,
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<Flags>))]
public enum Flags
{
    None = 0,
    Blue = 4,
    Red = 1,
    Green = 2,
    RG = 3,
    GB = 6,
    [JsonStringEnumMemberName("sp cial")]
    Special = 8,
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<Mixed>))]
public enum Mixed : long
{
    reD = 1,
    Red = 6,
    Green = 2,
    All = 7,
    High = 12,
    Neg = -2,
}

[JsonConverter(typeof(JsonStringEnumConverter<Bytes>))]
public enum Bytes : byte
{
    reD = 2,
    Red = 1,
    [JsonStringEnumMemberName("RED")]
    Loud = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<Signed>))]
public enum Signed : sbyte
{
    Red = -1,
    Green = 1,
    None = 0,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Unsigned : ulong
{
    Red = 1,
    K = 2,
    S = 3,
    Top = 1UL << 63,
}

[JsonConverter(typeof(JsonStringEnumConverter<Aliases>))]
public enum Aliases : short
{
    Second = 1,
    First = 1,
    Third = 1,
    [JsonStringEnumMemberName("1")]
    Number = 2,
    None = 0,
}

[JsonConverter(typeof(JsonStringEnumConverter<Letters>))]
public enum Letters : uint
{
    É = 1,
    \u017F = 2,
    \u212A = 4,
    [JsonStringEnumMemberName("x\"<é")]
    Escaped = 8,
}

[JsonConverter(typeof(JsonStringEnumConverter<NoNames>))]
public enum NoNames;

[Json]
public sealed partial class EnumValues
{
    public Plain Plain { get; set; }

    public Flags Flags { get; set; }

    public Mixed Mixed { get; set; }

    public Bytes Bytes { get; set; }

    public Signed Signed { get; set; }

    public Unsigned Unsigned { get; set; }

    public Aliases Aliases { get; set; }

    public Letters Letters { get; set; }

    public NoNames Nothing { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DayOfWeek Other { get; set; }

    public Plain? Optional { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter<HttpStatusCode>))]
    public HttpStatusCode? Status { get; set; }

    public List<Plain>? Several { get; set; }

    public Dictionary<string, Flags>? Table { get; set; }
}

[Json]
public sealed partial class EnumKeys
{
    public Dictionary<Plain, int>? ByPlain { get; set; }

    public Dictionary<Flags, int>? ByFlags { get; set; }

    public Dictionary<Signed, int>? BySigned { get; set; }

    public Dictionary<Unsigned, int>? ByUnsigned { get; set; }

    public IReadOnlyDictionary<DayOfWeek, int>? ByUnmarked { get; set; }
}

[Json(UseStringEnumConverter = true)]
public partial class EnumsByName
{
    public DayOfWeek Day { get; set; }

    public DayOfWeek? Perhaps { get; set; }

    public List<DayOfWeek> Days { get; set; } = [];

    public Dictionary<DayOfWeek, DayOfWeek> ByDay { get; set; } = [];

    public Scale Scale { get; set; }

    [JsonConverter(typeof(DayNumberConverter))]
    public DayOfWeek Own { get; set; }

    public Plain Marked { get; set; }
}

[JsonConverter(typeof(ScaleConverter))]
public enum Scale
{
    Low = 1,
    High,
}
