using System.Reflection;
using System.Text;
using System.Text.Json;
using Odinson.Tests.Generation;

namespace Odinson.Tests.Reading;

// Free-form values. JsonElement says what is right.
public sealed class JsonAnyTests
{
    public static TheoryData<string> Values =>
    [
        " [1 , 2]", "[]", "{}", """{ "a" : { "b" : [ true , false , null ] } , "a" : 2 }""", "\"a\\u0041\\u00e9\u00E9<\"", "\"\"", "\"\\u0000\\\"\\\\\"", "\"\u007f\"", "\"\U0001F600\\ud83d\\ude00\"", "1.50E+2", "-0", "1e999",
        "12345678901234567890", "true", "false", "null", "[[[]],[{}],{\"\":[]}]", "\n{\t\"x\\ny\"\r:\n1}\n",
    ];

    [Theory]
    [MemberData(nameof(Values))]
    public void AreReadAndWrittenAsInTheReference(string json) => Compare(json);

    [Fact]
    public void RandomOnesToo()
    {
        for (int seed = 0; seed < 300; seed++)
            Compare(Encoding.UTF8.GetString(new RandomDocument(seed).Write()));
    }

    [Theory]
    [MemberData(nameof(Values))]
    public void CutOffOnesAreErrors(string json)
    {
        byte[] whole = Encoding.UTF8.GetBytes(json);
        for (int length = 0; length < whole.Length; length++)
        {
            byte[] part = whole[..length];
            Assert.Equal(IsJson(part), Succeeds(() => JsonAny.FromJson(part)));
        }
    }

    // Reading leaves the text as it is, so what is wrong with it shows when it is needed.
    [Theory]
    [InlineData("22FF22")]
    [InlineData("7B22C3223A317D")]
    [InlineData("22C3285C6E22")]
    [InlineData("225C756438303022")]
    public void TextThatIsNotValidIsAnErrorInWriting(string hexadecimal)
    {
        JsonAny value = JsonAny.FromJson(Convert.FromHexString(hexadecimal));
        Assert.Contains("not valid UTF-8", Assert.ThrowsAny<JsonException>(() => value.ToJson()).Message, StringComparison.Ordinal);
        Assert.ThrowsAny<JsonException>(value.ToJsonUtf8Bytes);
    }

    [Fact]
    public void AreAsDeepAsOtherDocuments()
    {
        string deepest = new string('[', 64) + new string(']', 64);
        Assert.Equal(deepest, JsonAny.FromJson(deepest).ToJson());
        Assert.ThrowsAny<JsonException>(() => JsonAny.FromJson($"[{deepest}]"));

        // The value fits by itself, but not where it is put.
        var holder = new KeepsAll { Extra = new() { ["x"] = JsonAny.FromJson(deepest) } };
        Assert.ThrowsAny<JsonException>(holder.ToJson);
    }

    [Fact]
    public void PropertiesAreFoundByName()
    {
        JsonAny value = JsonAny.FromJson("""{"a":1,"b":{"c":[10,"x",{"d":null}]},"a":2,"\u00e9":3}""");

        Assert.Equal(2, value["a"].GetInt32());
        Assert.Equal(3, value["\u00E9"].GetInt32());
        Assert.Equal("x", value["b"]["c"][1].GetString());
        Assert.Equal(JsonValueKind.Null, value["b"]["c"][2]["d"].Kind);
        Assert.True(value.TryGetProperty("b", out JsonAny found));
        Assert.Equal("""{"c":[10,"x",{"d":null}]}""", found.ToJson());
        Assert.False(value.TryGetProperty("A", out JsonAny absent));
        Assert.Equal(JsonValueKind.Undefined, absent.Kind);
        Assert.Throws<KeyNotFoundException>(() => value["A"]);
        Assert.Throws<ArgumentNullException>(() => value.TryGetProperty(null!, out _));
        Assert.Equal(["a", "b", "a", "\u00E9"], value.Properties.Select(static property => property.Key));
    }

    [Fact]
    public void ItemsAreFoundByPlace()
    {
        JsonAny value = JsonAny.FromJson("[ 1 , [2] , 3 ]");

        Assert.Equal(1, value[0].GetInt32());
        Assert.Equal(3, value[2].GetInt32());
        Assert.Equal(["1", "[2]", "3"], value.Items.Select(static item => item.ToString()));
        Assert.Throws<ArgumentOutOfRangeException>(() => value[3]);
        Assert.Throws<ArgumentOutOfRangeException>(() => value[-1]);
        Assert.Empty(JsonAny.FromJson("[ ]").Items);
        Assert.Empty(JsonAny.FromJson("{ }").Properties);
    }

    [Fact]
    public void ScalarsAreReadAsTheirType()
    {
        Assert.Equal(-5, JsonAny.FromJson("-5").GetInt32());
        Assert.Equal(long.MinValue, JsonAny.FromJson("-9223372036854775808").GetInt64());
        Assert.Equal(ulong.MaxValue, JsonAny.FromJson("18446744073709551615").GetUInt64());
        Assert.Equal(1.5f, JsonAny.FromJson("1.5").GetSingle());
        Assert.Equal(1e300, JsonAny.FromJson("1e300").GetDouble());
        Assert.Equal(2.50m, JsonAny.FromJson("2.50").GetDecimal());
        Assert.True(JsonAny.FromJson("true").GetBoolean());
        Assert.Null(JsonAny.FromJson("null").GetString());
        Assert.Equal(7, JsonAny.FromJson("""{"X":7}""").GetValue<Point>().X);
    }

    [Fact]
    public void TheWrongKindIsAnError()
    {
        JsonAny text = JsonAny.FromJson("\"1\"");
        Assert.ThrowsAny<JsonException>(() => text.GetInt32());
        Assert.ThrowsAny<JsonException>(() => text.GetBoolean());
        Assert.ThrowsAny<JsonException>(() => text.Items);
        Assert.ThrowsAny<JsonException>(() => text.Properties);
        Assert.ThrowsAny<JsonException>(() => text["a"]);
        Assert.ThrowsAny<JsonException>(() => text[0]);
        Assert.ThrowsAny<JsonException>(() => JsonAny.FromJson("1").GetString());
        Assert.ThrowsAny<JsonException>(() => JsonAny.FromJson("1.0").GetInt32());
        Assert.ThrowsAny<JsonException>(() => JsonAny.FromJson("""{"\ud800":1}""").Properties.Count());
        Assert.ThrowsAny<JsonException>(() => JsonAny.FromJson("""{"\ud800":1}""").Properties.First());
    }

    // The first error counts.
    [Fact]
    public void NoValueIsAnErrorEvenAfterOneInAnother()
    {
        JsonAny wrongText = JsonAny.FromJson("""["\ud800"]""");
        Assert.Throws<InvalidOperationException>(() => new TwoValues(default, wrongText).ToJson());
        Assert.Throws<JsonException>(() => new TwoValues(wrongText, default).ToJson());
    }

    [Fact]
    public void NoValueIsNotNull()
    {
        JsonAny none = default;

        Assert.Equal(JsonValueKind.Undefined, none.Kind);
        Assert.Equal("", none.ToString());
        Assert.Throws<InvalidOperationException>(none.ToJson);
        Assert.ThrowsAny<JsonException>(() => none.GetString());
        Assert.ThrowsAny<JsonException>(() => none.Items);
        Assert.NotEqual(none, JsonAny.FromJson("null"));
    }

    [Fact]
    public void CanBeMadeFromValues()
    {
        Assert.Equal("\"a\\u003C\"", JsonAny.From("a<").ToJson());
        Assert.Equal("null", JsonAny.From((string?)null).ToJson());
        Assert.Equal("true", JsonAny.From(true).ToJson());
        Assert.Equal("5", JsonAny.From(5).ToJson());
        Assert.Equal("18446744073709551615", JsonAny.From(ulong.MaxValue).ToJson());
        Assert.Equal("1.5", JsonAny.From(1.5).ToJson());
        Assert.Equal("0.1", JsonAny.From(0.1f).ToJson());
        Assert.Equal("2.50", JsonAny.From(2.50m).ToJson());
        Assert.Equal(7, JsonAny.From(new Point { X = 7 })["X"].GetInt32());
        Assert.Equal("null", JsonAny.From<KeepsAll>(null).ToJson());
        Assert.Throws<ArgumentException>(() => JsonAny.From(double.NaN));
        Assert.Throws<ArgumentException>(() => JsonAny.From(float.NaN));
    }

    [Fact]
    public void AreEqualIfTheirTextIs()
    {
        JsonAny value = JsonAny.FromJson("""{"a":[1,2],"b":[1,2],"c":[1, 2]}""");

        Assert.Equal(value["a"], value["b"]);
        Assert.Equal(value["a"].GetHashCode(), value["b"].GetHashCode());
        Assert.NotEqual(value["a"], value["c"]);
        Assert.False(value.Equals("text"));
    }

    [Fact]
    public void KeepNothingOfTheInput()
    {
        byte[] input = "{\"a\":1}"u8.ToArray();
        JsonAny value = JsonAny.FromJson(input);
        input.AsSpan().Clear();
        Assert.Equal("""{"a":1}""", value.ToString());
    }

    // The type is written by hand, and so are these methods.
    [Fact]
    public void HasEveryMethodThatIsGenerated()
    {
        Assert.Equal(Methods(typeof(Point)), Methods(typeof(JsonAny)));
        static string[] Methods(Type type) =>
        [
            .. type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(static method => method.Name.Contains("Json", StringComparison.Ordinal))
                .Select(method => $"{method}{string.Concat(method.GetParameters().Select(static parameter => $" {parameter.Name}{parameter.HasDefaultValue}"))}".Replace(type.FullName!, "T", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal),
        ];
    }

    [Fact]
    public async Task EveryWayInAndOutWorks()
    {
        const string Json = """{"a":[1,"\u00E9"]}""";
        byte[] utf8 = Encoding.UTF8.GetBytes(Json);
        var output = new MemoryStream();
        await JsonAny.WriteJsonLinesAsync(output, JsonAny.FromJsonArrayAsync(new MemoryStream(Encoding.UTF8.GetBytes($"[{Json}, null, 5]"))));
        Assert.Equal($"{Json}\nnull\n5\n", Encoding.UTF8.GetString(output.ToArray()));
        Assert.Equal([Json, "null"], JsonAny.FromJsonArray(Encoding.UTF8.GetBytes($"[{Json},null]"))!.Select(static value => value.ToJson()));

        Assert.Equal(Json, JsonAny.FromJson(new ReadOnlyMemory<byte>(utf8)).ToJson());
        Assert.Equal(Json, JsonAny.FromJson(new System.Buffers.ReadOnlySequence<byte>(utf8)).ToJson());
        Assert.Equal(Json, JsonAny.FromJson(new MemoryStream(utf8)).ToJson());
        Assert.Equal(Json, (await JsonAny.FromJsonAsync(new MemoryStream(utf8))).ToJson());
        Assert.Equal(utf8, JsonAny.FromJson(Json).ToJsonUtf8Bytes());
    }

    private static void Compare(string json)
    {
        using JsonDocument expected = JsonDocument.Parse(json);
        JsonAny actual = JsonAny.FromJson(json);
        Assert.Equal(JsonSerializer.Serialize(expected.RootElement), actual.ToJson());
        CompareParts(expected.RootElement, actual);
    }

    private static void CompareParts(JsonElement expected, JsonAny actual)
    {
        Assert.Equal(expected.ValueKind, actual.Kind);
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                Assert.Equal(expected.EnumerateObject().Select(static property => property.Name), actual.Properties.Select(static property => property.Key));
                foreach ((JsonProperty theirs, KeyValuePair<string, JsonAny> ours) in expected.EnumerateObject().Zip(actual.Properties))
                {
                    CompareParts(theirs.Value, ours.Value);
                    Assert.Equal(JsonSerializer.Serialize(expected.GetProperty(theirs.Name)), actual[theirs.Name].ToJson());
                }

                break;
            case JsonValueKind.Array:
                Assert.Equal(expected.GetArrayLength(), actual.Items.Count());
                foreach ((JsonElement theirs, JsonAny ours) in expected.EnumerateArray().Zip(actual.Items))
                    CompareParts(theirs, ours);
                break;
            case JsonValueKind.String:
                Assert.Equal(expected.GetString(), actual.GetString());
                Assert.Equal(expected.ToString(), actual.ToString());
                break;
            default:
                Assert.Equal(expected.GetRawText(), actual.ToString());
                break;
        }
    }

    private static bool IsJson(byte[] json) => Succeeds(() => JsonDocument.Parse(json).Dispose());

    private static bool Succeeds(Action run)
    {
        try
        {
            run();
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

[Json]
public partial record TwoValues(JsonAny First, JsonAny Second);
