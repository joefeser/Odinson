using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Converters that write one value, each in one of the ways that the pages show or allow.
public sealed class CorrectConverterTests
{
    private static readonly Detail Detail = new(1, [new(2, null), new(3, [])]);
    private static readonly JsonAny Any = JsonAny.FromJson("""{"a":{"b":[1,{}]},"c":"d"}""");
    private static readonly Loop Loop = NewLoop();

    private static readonly (string Json, Script Write)[] Scripts =
    [
        ("-3.5", static (ref JsonWriter writer) => writer.WriteNumber(-3.5)),
        ("\"10.0.0.1\"", static (ref JsonWriter writer) => writer.WriteString("10.0.0.1")),
        ("null", static (ref JsonWriter writer) => writer.WriteString((string?)null)),
        ("null", static (ref JsonWriter writer) => writer.WriteNull()),
        ("{}", static (ref JsonWriter writer) =>
        {
            writer.WriteStartObject();
            writer.WriteEndObject();
        }),
        ("[]", static (ref JsonWriter writer) =>
        {
            writer.WriteStartArray();
            writer.WriteEndArray();
        }),

        // As in "Objects and arrays".
        ("""{"closed":true,"xy":[0,0,3,4]}""", static (ref JsonWriter writer) =>
        {
            writer.WriteStartObject();
            writer.WritePropertyName("closed");
            writer.WriteBoolean(true);
            writer.WritePropertyName("xy");
            writer.WriteStartArray();
            foreach (int number in (int[])[0, 0, 3, 4])
                writer.WriteNumber(number);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }),
        ("""{"a":{"b":{},"c":[{"d":1},{"e":2,"f":"g"}]},"h":null}""", static (ref JsonWriter writer) =>
        {
            writer.WriteStartObject();
            writer.WritePropertyName("a");
            writer.WriteStartObject();
            writer.WritePropertyName("b");
            writer.WriteStartObject();
            writer.WriteEndObject();
            writer.WritePropertyName("c");
            writer.WriteStartArray();
            writer.WriteStartObject();
            writer.WritePropertyName("d");
            writer.WriteNumber(1);
            writer.WriteEndObject();
            writer.WriteStartObject();
            writer.WritePropertyName("e");
            writer.WriteNumber(2UL);
            writer.WritePropertyName("f");
            writer.WriteString("g".AsSpan());
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WritePropertyName("h");
            writer.WriteNull();
            writer.WriteEndObject();
        }),

        // Values of other types, each alone, in an array and in an object.
        .. Everywhere(Detail.ToJson(), static (ref JsonWriter writer) => writer.WriteValue(Detail)),
        .. Everywhere(Detail.ToJson(), static (ref JsonWriter writer) => Detail.WriteJson(ref writer)),
        .. Everywhere("null", static (ref JsonWriter writer) => writer.WriteValue<Detail>(null)),
        .. Everywhere(Any.ToJson(), static (ref JsonWriter writer) => writer.WriteValue(Any)),
        .. Everywhere(Any.ToJson(), static (ref JsonWriter writer) => Any.WriteJson(ref writer)),
        .. Everywhere("\"t\"", static (ref JsonWriter writer) => WriterCalls.Text.WriteJson(ref writer)),
        .. Everywhere(WriterCalls.Typed.ToJson(), static (ref JsonWriter writer) => WriterCalls.Typed.WriteJson(ref writer)),
        .. Everywhere(Loop.ToJson(), static (ref JsonWriter writer) => Loop.WriteJson(ref writer)),
        .. Everywhere("""{"$type":"round","Radius":2,"Name":"r"}""", static (ref JsonWriter writer) => ((Figure)new Round { Name = "r", Radius = 2 }).WriteJson(ref writer)),

        // Another converter's method.
        .. Everywhere("\"5 E\"", static (ref JsonWriter writer) => MoneyConverter.Write(ref writer, new Money(5, "E"))),
        .. Everywhere("""{"In":[true]}""", static (ref JsonWriter writer) => new Scripted(new(static (ref JsonWriter inner) =>
        {
            inner.WriteStartArray();
            inner.WriteBoolean(true);
            inner.WriteEndArray();
        })).WriteJson(ref writer)),
    ];

    public static TheoryData<int> Numbers => [.. Enumerable.Range(0, Scripts.Length)];

    [Theory]
    [MemberData(nameof(Numbers))]
    public async Task ACorrectConverterIsAccepted(int number)
    {
        (string json, Script script) = Scripts[number];
        var scripts = new ScriptedList(new(script), [new(script), new(script)], 1);
        string expected = $$"""{"First":{{json}},"More":[{{json}},{{json}}],"Last":1}""";

        Assert.Equal(expected, scripts.ToJson());

        using var stream = new MemoryStream();
        await ScriptedList.WriteJsonArrayAsync(stream, new[] { scripts, scripts }.ToAsyncEnumerable());
        Assert.Equal($"[{expected},{expected}]", Encoding.UTF8.GetString(stream.ToArray()));
    }

    private static IEnumerable<(string Json, Script Write)> Everywhere(string json, Script write)
    {
        yield return (json, write);
        yield return ($"[{json},{json}]", (ref JsonWriter writer) =>
        {
            writer.WriteStartArray();
            write(ref writer);
            write(ref writer);
            writer.WriteEndArray();
        });
        yield return ($$$"""{"a":{{{json}}},"b":{"c":{{{json}}},"d":1}}""", (ref JsonWriter writer) =>
        {
            writer.WriteStartObject();
            writer.WritePropertyName("a");
            write(ref writer);
            writer.WritePropertyName("b");
            writer.WriteStartObject();
            writer.WritePropertyName("c");
            write(ref writer);
            writer.WritePropertyName("d");
            writer.WriteNumber(1);
            writer.WriteEndObject();
            writer.WriteEndObject();
        });
    }

    private static Loop NewLoop()
    {
        var loop = new Loop { Number = 1 };
        loop.Next = loop;
        return loop;
    }
}

public delegate void Script(ref JsonWriter writer);

[JsonConverter(typeof(ScriptConverter))]
public readonly record struct ScriptValue(Script Write);

public static class ScriptConverter
{
    public static ScriptValue Read(ref JsonReader reader) => throw new NotSupportedException();

    public static void Write(ref JsonWriter writer, ScriptValue value) => value.Write(ref writer);
}

[Json]
public partial record ScriptedList(ScriptValue First, List<ScriptValue> More, int Last);

// A converter inside the value that a converter writes.
[Json]
public partial record Scripted(ScriptValue In);

[Json]
public partial record Detail(int Id, List<Detail>? Parts);

[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Loop
{
    public int Number { get; set; }

    public Loop? Next { get; set; }
}

[Json]
[JsonDerivedType(typeof(Round), "round")]
public abstract partial class Figure
{
    public string? Name { get; set; }
}

[Json]
public partial class Round : Figure
{
    public double Radius { get; set; }
}
