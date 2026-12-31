using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Odinson.Documents;

namespace Odinson.Tests.Generation;

// Members that a type doesn't know. System.Text.Json says what is right, with a twin of each type that has JsonElement in the
// place of JsonValue.
public sealed class ExtraMemberTests
{
    public static TheoryData<string> Documents =>
    [
        """{"A":1,"x":2,"y":[1, 2 ],"z":null}""", """{"x":1,"x":2,"A":3}""", """{"x":"a\u0041\u00e9<\u0000\/"}""", """{"x":{ "b" : 1.50e+2 , "b":2, "c\u00e9":[ {} , [ ] ]}}""",
        """{"\u0078":1,"x\u0079":2}""", """{"a":1}""", """{"Ignored":5,"q":1}""", """{"Ignored":{"a":[1]},"A":1}""", """{"ReadOnly":5}""", """{"Extra":{"q":1}}""", """{"Extra":null}""",
        """{"$id":"1"}""", """{"":1}""", "{\"\u00E9<\":\"\U0001F600\"}", "null", "{}", """{"x":[1,]}""", """{"x":01}""", """{"x":}""", """{"x"}""", """{"x":1""", """{"x":[}""", """{"x":tru}""",
        """{"x":"a""", """{"x":"\q"}""", """{"x":1}x""", """{"x":1e999,"y":-0,"z":12345678901234567890.10}""", """{"Named":1,"other":2}""", """{"OnlyRead":3,"NeverWritten":4,"t":5}""",
    ];

    [Theory]
    [MemberData(nameof(Documents))]
    public void AreKeptAndWrittenLast(string json)
    {
        Compare<KeepsAll, KeepsAllTwin>(json);
        Compare<KeepsWithConstructor, KeepsWithConstructorTwin>(json);
        Compare<KeepsInit, KeepsInitTwin>(json);
        Compare<KeepsInStruct, KeepsInStructTwin>(json);
        Compare<AddsToOwn, AddsToOwnTwin>(json);
        Compare<KeepsOnly, KeepsOnlyTwin>(json);
        Compare<InheritsExtra, InheritsExtraTwin>(json);
        Compare<MayBeFirst, MayBeFirstTwin>(json);
        Judge.Read<RejectsOthers>(json);
    }

    [Fact]
    public void AreWrittenAfterMembersThatMayBeAbsent()
    {
        foreach (int? first in new int?[] { null, 1 })
        {
            foreach (int? second in new int?[] { null, 2 })
            {
                foreach (string extra in new[] { "{}", """{"x":1}""", """{"x":1,"y":[2],"First":3}""" })
                {
                    var ours = new MayBeFirst { First = first, Second = second, Extra = JsonValue.FromJson(extra).Properties.ToDictionary() };
                    var theirs = new MayBeFirstTwin { First = first, Second = second, Extra = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(extra) };
                    Assert.Equal(JsonSerializer.Serialize(theirs), ours.ToJson());
                }
            }
        }
    }

    [Fact]
    public void AreAbsentWhereNoneCame()
    {
        Assert.Null(KeepsAll.FromJson("""{"A":1}""")!.Extra);
        Assert.Same(SharesOwn.Own, SharesOwn.FromJson("""{"n":2}""")!.Extra);
    }

    [Fact]
    public void AreNotSetAfterAnError() => Assert.ThrowsAny<JsonException>(() => FailsOnExtra.FromJson("""{"x":1,"A":"wrong"}"""));

    [Fact]
    public void NeedAValidNameAndText()
    {
        Assert.ThrowsAny<JsonException>(() => KeepsAll.FromJson("""{"\ud800":1}"""));
        Assert.ThrowsAny<JsonException>(() => KeepsAll.FromJson([(byte)'{', (byte)'"', 0xFF, (byte)'"', (byte)':', (byte)'1', (byte)'}']));

        // As in System.Text.Json, nobody looks into a string until it is used.
        KeepsAll kept = KeepsAll.FromJson("""{"x":"\ud800"}""")!;
        Assert.ThrowsAny<JsonException>(kept.ToJson);
        Assert.ThrowsAny<JsonException>(() => kept.Extra!["x"].GetString());
    }

    [Fact]
    public void WithoutAValueCannotBeWritten() =>
        Assert.Throws<InvalidOperationException>(new KeepsAll { Extra = new() { ["x"] = default } }.ToJson);

    private static void Compare<TOurs, TTheirs>(string json)
        where TOurs : IJson<TOurs>
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(json);
        string expected = Try(() => JsonSerializer.Serialize(JsonSerializer.Deserialize<TTheirs>(utf8)));
        string actual = Try(() => JsonSource.Read<TOurs>(utf8.AsSpan()) is { } value ? JsonTarget.ToText(value) : "null");
        Assert.True(expected == actual, $"{typeof(TOurs).Name} {json}\nexpected {expected}\nactual   {actual}");
    }

    private static string Try(Func<string> run)
    {
        try
        {
            return run();
        }
        catch (JsonException)
        {
            return "an error";
        }
    }
}

[Json]
public sealed partial class KeepsAll
{
    public int A { get; set; }

    [JsonIgnore]
    public int Ignored { get; set; }

    public int ReadOnly => 4;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)]
    public int OnlyRead { get; set; } = 6;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]
    public int NeverWritten { get; set; }

    [JsonExtensionData, JsonPropertyOrder(-5), JsonPropertyName("unused")]
    public Dictionary<string, JsonValue>? Extra { get; set; }

    [JsonPropertyName("Named")]
    public int Other { get; set; }
}

[Json]
public sealed partial class KeepsWithConstructor(int a)
{
    public int A { get; } = a;

    [JsonExtensionData]
    public IDictionary<string, JsonValue>? Extra { get; set; }
}

[Json]
public sealed partial class KeepsInit
{
    public required int A { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonValue>? Extra { get; init; }
}

[Json]
public partial struct KeepsInStruct
{
    public int A { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonValue>? Extra { get; set; }
}

[Json]
public sealed partial class AddsToOwn
{
    public static Dictionary<string, JsonValue> Own { get; } = new() { ["n"] = JsonValue.From(1), ["x"] = JsonValue.From(1) };

    public int A { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonValue> Extra { get; set; } = new(Own);
}

[Json]
public sealed partial class KeepsOnly
{
    [JsonExtensionData]
    public Dictionary<string, JsonValue>? Extra { get; set; }
}

public class HasExtra
{
    [JsonExtensionData]
    public Dictionary<string, JsonValue>? Extra { get; set; }
}

[Json]
public sealed partial class InheritsExtra : HasExtra
{
    public int A { get; set; }
}

[Json]
public sealed partial class MayBeFirst
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? First { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonValue>? Extra { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Second { get; set; }
}

[Json]
public sealed partial class SharesOwn
{
    public static Dictionary<string, JsonValue> Own { get; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonValue> Extra { get; set; } = Own;
}

[Json]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed partial class RejectsOthers
{
    public int A { get; set; }

    [JsonIgnore]
    public int Ignored { get; set; }

    public int ReadOnly => 4;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)]
    public int OnlyRead { get; set; } = 6;
}

[Json]
public sealed partial class FailsOnExtra
{
    public int A { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonValue>? Extra
    {
        get => null;
        set => throw new InvalidOperationException("This setter must not run.");
    }
}

public sealed class KeepsAllTwin
{
    public int A { get; set; }

    [JsonIgnore]
    public int Ignored { get; set; }

    public int ReadOnly => 4;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)]
    public int OnlyRead { get; set; } = 6;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]
    public int NeverWritten { get; set; }

    [JsonExtensionData, JsonPropertyOrder(-5), JsonPropertyName("unused")]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    [JsonPropertyName("Named")]
    public int Other { get; set; }
}

public sealed class KeepsWithConstructorTwin(int a)
{
    public int A { get; } = a;

    [JsonExtensionData]
    public IDictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class KeepsInitTwin
{
    public required int A { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; init; }
}

public struct KeepsInStructTwin
{
    public int A { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class AddsToOwnTwin
{
    public static Dictionary<string, JsonElement> Own { get; } = new() { ["n"] = JsonDocument.Parse("1").RootElement, ["x"] = JsonDocument.Parse("1").RootElement };

    public int A { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement> Extra { get; set; } = new(Own);
}

public sealed class KeepsOnlyTwin
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public class HasExtraTwin
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class InheritsExtraTwin : HasExtraTwin
{
    public int A { get; set; }
}

public sealed class MayBeFirstTwin
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? First { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Second { get; set; }
}
