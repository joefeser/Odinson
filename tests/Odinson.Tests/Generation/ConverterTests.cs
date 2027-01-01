using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

public sealed class ConverterTests
{
    [Fact]
    public void AConverterDoesWhatItDoesInTheReference()
    {
        Judge.Everything(new Converted());
        Judge.Everything(new Converted
        {
            Price = new Money(1.5m, "EUR"),
            Discount = new Money(-2, "é"),
            Parts = [new Money(1, "A"), new Money(2, "B")],
            Shapes = new() { ["a"] = new Shape { Name = "n", Sides = { 1.5, 2 }, Corner = new Point { X = 3 } }, ["b"] = null },
            Outline = new Shape(),
            At = DateTime.UnixEpoch.AddSeconds(5),
            Until = DateTime.UnixEpoch.AddSeconds(-7),
            Tags = ["x", "y"],
            Number = -1,
        });
        Judge.Everything(new ConvertedRecord(1, new Money(3, "C")));
    }

    [Fact]
    public void TheDocumentedExampleWorks()
    {
        const string Json = """{"City":"Oslo","Temperature":-3.5,"Yesterday":null}""";
        Assert.Equal(new Weather("Oslo", new Celsius(-3.5), null), Weather.FromJson(Json));
        Assert.Equal(Json, new Weather("Oslo", new Celsius(-3.5), null).ToJson());
        Assert.Equal(new Celsius(1), Weather.FromJson("""{"Yesterday":1}""")!.Yesterday);
    }

    [Theory]
    [InlineData("1.0")]
    [InlineData("1.5 ")]
    [InlineData("1e2")]
    [InlineData("-1E2")]
    public void AConverterNeverSeesAPartOfANumber(string json)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(json);
        Assert.ThrowsAny<JsonException>(() => new JsonReader(utf8).GetInt32());
        Assert.ThrowsAny<JsonException>(() => new JsonReader(utf8).GetInt64());
        Assert.ThrowsAny<JsonException>(() => new JsonReader(utf8).GetUInt64());
    }

    [Fact]
    public void AConverterCanCallTypesWithConverters() =>
        Judge.Everything(new Store(new Crate(new ConvertedRecord(1, new Money(3, "C")), new ConvertedRecord(-1, new Money(4, "D"))), new Money(5, "E")));

    [Theory]
    [InlineData("""{"Price":null}""")]
    [InlineData("""{"Discount":null,"Parts":null,"Shapes":null,"Outline":null,"Until":null,"Tags":null,"Number":null}""")]
    [InlineData("""{"Price":"1"}""")]
    [InlineData("""{"Price":{"Amount":1}}""")]
    [InlineData("""{"Parts":["1 A",null]}""")]
    [InlineData("""{"Parts":[ "1 A" , "2 B" ] , "At" : 3 }""")]
    [InlineData("""{"Outline":{}}""")]
    [InlineData("""{"Outline":[]}""")]
    [InlineData("""{"Outline":{"other":[1,{"a":[]}],"name":"n","sides":[],"corner":{"X":1,"Z":{}}}}""")]
    [InlineData("""{"Outline":{"corner":null}}""")]
    [InlineData("""{"Outline":{"sides":[1,"2"]}}""")]
    [InlineData("""{"Outline":{"sides":[1}}""")]
    [InlineData("""{"At":2147483648}""")]
    public void ADocumentIn(string json) => Judge.Read<Converted>(json);

    [Theory]
    [InlineData("""{"Price":"1"}""", "$.Price", 9)]
    [InlineData("""{"Parts":["1 A", "x"]}""", "$.Parts[1]", 17)]
    [InlineData("""{"Outline":{"sides":[1,"2"]}}""", "$.Outline.sides[1]", 23)]
    [InlineData("""{"Outline":{"corner":{"X":"a"}}}""", "$.Outline.corner.X", 26)]
    public async Task AnErrorSaysWhereItIs(string json, string path, long position)
    {
        var error = Assert.Throws<JsonException>(() => Converted.FromJson(json));
        Assert.Equal((path, 0L, position), (error.Path, error.LineNumber, error.BytePositionInLine));

        // The same inside a stream of many.
        await using IAsyncEnumerator<Converted?> values = Converted.FromJsonArrayAsync(new MemoryStream(Encoding.UTF8.GetBytes($"[{{}},\n {json}]"))).GetAsyncEnumerator();
        Assert.True(await values.MoveNextAsync());
        error = await Assert.ThrowsAsync<JsonException>(async () => await values.MoveNextAsync());
        Assert.Equal(($"$[1]{path[1..]}", 1L, position + 1), (error.Path, error.LineNumber, error.BytePositionInLine));
    }

    [Fact]
    public void WhatAConverterThrowsIsKept()
    {
        var error = Assert.Throws<JsonException>(() => Faulty.FromJson("""{"Own":1}"""));
        Assert.StartsWith("Not this. Path: $.Own |", error.Message, StringComparison.Ordinal);
        Assert.Equal("Not this.", Assert.IsType<JsonException>(error.InnerException).Message);
        Assert.StartsWith("The converter can't use this value.", Assert.Throws<JsonException>(() => Converted.FromJson("""{"Price":"1"}""")).Message, StringComparison.Ordinal);

        // One that names a place already, and one of another type, come as they are.
        Assert.Equal("$.x", Assert.Throws<JsonException>(() => Faulty.FromJson("""{"Located":1}""")).Path);
        Assert.Throws<FormatException>(() => Faulty.FromJson("""{"Other":1}"""));
    }

    // The first error counts, not what a converter makes of it.
    [Fact]
    public void AConverterCannotHideAnError()
    {
        var error = Assert.Throws<JsonException>(() => Faulty.FromJson("""{"Hidden":"x"}"""));
        Assert.StartsWith("This is not a number", error.Message, StringComparison.Ordinal);
        Assert.Null(error.InnerException);
    }

    [Fact]
    public void EveryMethodForConvertersThrowsAtOnce()
    {
        Use[] uses =
        [
            static (ref JsonReader reader) => reader.TryGetNull(), static (ref JsonReader reader) => reader.GetBoolean(),
            static (ref JsonReader reader) => reader.GetInt32(), static (ref JsonReader reader) => reader.GetInt64(),
            static (ref JsonReader reader) => reader.GetUInt64(), static (ref JsonReader reader) => reader.GetSingle(),
            static (ref JsonReader reader) => reader.GetDouble(), static (ref JsonReader reader) => reader.GetDecimal(),
            static (ref JsonReader reader) => reader.GetString(), static (ref JsonReader reader) => reader.GetValue<Line>(),
            static (ref JsonReader reader) => reader.SkipValue(), static (ref JsonReader reader) => reader.EnterObject(),
            static (ref JsonReader reader) => reader.EnterArray(), static (ref JsonReader reader) => reader.GetPropertyName(),
        ];
        foreach (Use use in uses)
        {
            Assert.Throws<JsonException>(() =>
            {
                var reader = new JsonReader("nul"u8);
                use(ref reader);
            });
        }

        Assert.Throws<JsonException>(() =>
        {
            var reader = new JsonReader("[1 2]"u8);
            reader.EnterArray();
            reader.GetInt32();
            reader.NextItem();
        });
        Assert.Throws<JsonException>(() =>
        {
            var reader = new JsonReader("{\"a\":1 2}"u8);
            reader.EnterObject();
            reader.GetPropertyName();
            reader.GetInt32();
            reader.NextProperty();
        });
    }

    [Fact]
    public void ANumberOfEachKindIsRead()
    {
        var reader = new JsonReader("[-1,18446744073709551615,1.5,2.5,3.5,false]"u8);
        Assert.True(reader.EnterArray());
        Assert.Equal(-1, reader.GetInt64());
        Assert.True(reader.NextItem());
        Assert.Equal(ulong.MaxValue, reader.GetUInt64());
        Assert.True(reader.NextItem());
        Assert.Equal(1.5f, reader.GetSingle());
        Assert.True(reader.NextItem());
        Assert.Equal(2.5, reader.GetDouble());
        Assert.True(reader.NextItem());
        Assert.Equal(3.5m, reader.GetDecimal());
        Assert.True(reader.NextItem());
        Assert.False(reader.GetBoolean());
        Assert.False(reader.NextItem());
    }

    [Theory]
    [InlineData(" {}", JsonValueKind.Object)]
    [InlineData("[", JsonValueKind.Array)]
    [InlineData("\"", JsonValueKind.String)]
    [InlineData("true", JsonValueKind.True)]
    [InlineData("false", JsonValueKind.False)]
    [InlineData("null", JsonValueKind.Null)]
    [InlineData("-1", JsonValueKind.Number)]
    [InlineData("9", JsonValueKind.Number)]
    [InlineData("0", JsonValueKind.Number)]
    [InlineData("+1", JsonValueKind.Undefined)]
    [InlineData(" ", JsonValueKind.Undefined)]
    public void AConverterCanLookAtTheKindOfValue(string json, JsonValueKind kind) => Assert.Equal(kind, new JsonReader(Encoding.UTF8.GetBytes(json)).PeekValueKind());

    [Theory]
    [InlineData("""{"Nothing":1}""")]
    [InlineData("""{"Two":1,"Nothing":2}""")]
    [InlineData("""{"Two":1}""")]
    [InlineData("""{"Half":{"a":1}}""")]
    [InlineData("""{"Half":[1,2]}""")]
    [InlineData("""{"Beyond":[1,2]}""")]
    public void AConverterReadsExactlyOneValue(string json) =>
        Assert.StartsWith("The converter read too much or not enough.", Assert.Throws<JsonException>(() => Faulty.FromJson(json)).Message, StringComparison.Ordinal);

    [Theory]
    [InlineData(FaultyWrite.Nothing)]
    [InlineData(FaultyWrite.Two)]
    [InlineData(FaultyWrite.TwoStarts)]
    [InlineData(FaultyWrite.Half)]
    [InlineData(FaultyWrite.NameOnly)]
    [InlineData(FaultyWrite.EndOnly)]
    public void AConverterWritesExactlyOneValue(FaultyWrite fault) =>
        Assert.Equal("The converter wrote too much or not enough.", Assert.Throws<JsonException>(() => new FaultyWriter(fault, 1).ToJson()).Message);

    // Every sequence of up to five calls: what System.Text.Json's writer accepts as one value is the member's value, and
    // everything else is an error.
    [Fact]
    public void AConverterCannotDamageTheDocument()
    {
        for (int length = 0, count = 1; length <= 5; length++, count *= WriterCalls.Kinds)
        {
            for (int number = 0; number < count; number++)
            {
                var calls = new WriterCalls(number, length);
                string? value = calls.Reference();
                if (value is null)
                    Assert.Equal("The converter wrote too much or not enough.", Assert.Throws<JsonException>(() => new Caller(1, calls, 2).ToJson()).Message);
                else
                    Assert.Equal($$"""{"Before":1,"Calls":{{value}},"After":2}""", new Caller(1, calls, 2).ToJson());
            }
        }
    }

    [Theory]
    [InlineData(40)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(-3)]
    public void AConverterCannotDamageTheObjectsThatAreOpen(int levels) =>
        Assert.Equal("The converter wrote too much or not enough.", Assert.Throws<JsonException>(() => new Unbalanced { Inner = new Unbalanced { Levels = levels } }.ToJson()).Message);

    [Theory]
    [InlineData("truex")]
    [InlineData("nullx")]
    [InlineData("1x")]
    [InlineData("1.5x")]
    [InlineData("1.5.5")]
    public void AConverterDoesNotSeeAValueThatIsCutOutOfSomethingElse(string json)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        Assert.Throws<JsonException>(() =>
        {
            var reader = new JsonReader(bytes);
            _ = json[0] switch
            {
                't' => reader.GetBoolean() ? 1 : 0,
                'n' => reader.TryGetNull() ? 1 : 0,
                _ => json.Contains('.') ? reader.GetDouble() : reader.GetInt32(),
            };
        });
    }

    [Fact]
    public void ValuesThatContainEachOtherEnd()
    {
        var ring = new Ring();
        ring.Next = ring;

        Assert.Throws<JsonException>(() => new RingOwner(ring).ToJson());
        Assert.Throws<JsonException>(() => new RingOwner(ring).TryWriteJson(new byte[10], out _));
        Assert.Throws<JsonException>(() => new RingOwner(ring).TryWriteJson(new byte[80], out _));
        Assert.Equal("""{"Ring":[[[]]]}""", new RingOwner(new Ring { Next = new Ring { Next = new Ring() } }).ToJson());
        Assert.False(new RingOwner(new Ring { Next = new Ring { Next = new Ring() } }).TryWriteJson(new byte[9], out _));
    }
}

public enum FaultyWrite
{
    Nothing,
    Two,
    TwoStarts,
    Half,
    NameOnly,
    EndOnly,
}

// Up to five calls of a writer's methods, one for each digit of the number.
[JsonConverter(typeof(WriterCallsConverter))]
public readonly record struct WriterCalls(int Number, int Length)
{
    public const int Kinds = 9;

    public static readonly ConvertedRecord Typed = new(1, new Money(3, "C"));
    public static readonly JsonAny Text = JsonAny.FromJson("\"t\"");
    public static readonly JsonAny Members = JsonAny.FromJson("""{"a":{"b":1,"c":[1,2]},"d":null}""");

    public IEnumerable<int> Calls()
    {
        for (int i = 0, rest = Number; i < Length; i++, rest /= Kinds)
            yield return rest % Kinds;
    }

    // Null if the calls don't write one whole value.
    public string? Reference()
    {
        using var output = new MemoryStream();
        using var writer = new Utf8JsonWriter(output);
        try
        {
            foreach (int call in Calls())
            {
                switch (call)
                {
                    case 0: writer.WriteStartObject(); break;
                    case 1: writer.WriteEndObject(); break;
                    case 2: writer.WriteStartArray(); break;
                    case 3: writer.WriteEndArray(); break;
                    case 4: writer.WritePropertyName("a"); break;
                    case 5: writer.WriteNumberValue(1); break;
                    case 6: writer.WriteRawValue(Typed.ToJson()); break;
                    case 7: writer.WriteRawValue(Text.ToJson()); break;
                    default: writer.WriteRawValue(Members.ToJson()); break;
                }
            }
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        writer.Flush();
        return writer.CurrentDepth == 0 && output.Length > 0 ? Encoding.UTF8.GetString(output.ToArray()) : null;
    }
}

public static class WriterCallsConverter
{
    public static WriterCalls Read(ref JsonReader reader) => throw new NotSupportedException();

    public static void Write(ref JsonWriter writer, WriterCalls value)
    {
        foreach (int call in value.Calls())
        {
            switch (call)
            {
                case 0: writer.WriteStartObject(); break;
                case 1: writer.WriteEndObject(); break;
                case 2: writer.WriteStartArray(); break;
                case 3: writer.WriteEndArray(); break;
                case 4: writer.WritePropertyName("a"); break;
                case 5: writer.WriteNumber(1); break;
                case 6: WriterCalls.Typed.WriteJson(ref writer); break;
                case 7: WriterCalls.Text.WriteJson(ref writer); break;
                default: WriterCalls.Members.WriteJson(ref writer); break;
            }
        }
    }
}

[Json]
public partial record Caller(int Before, WriterCalls Calls, int After);

[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Unbalanced
{
    [JsonConverter(typeof(LevelsConverter))]
    public int Levels { get; set; }

    public Unbalanced? Inner { get; set; }

    private static class LevelsConverter
    {
        public static int Read(ref JsonReader reader) => reader.GetInt32();

        // Opens arrays without closing them, or closes some that it didn't open.
        public static void Write(ref JsonWriter writer, int value)
        {
            if (value == 0)
                writer.WriteNull();
            for (int i = 0; i < value; i++)
                writer.WriteStartArray();
            for (int i = 0; i > value; i--)
                writer.WriteEndArray();
        }
    }
}

internal delegate void Use(ref JsonReader reader);

[Json]
public partial record FaultyWriter([property: JsonConverter(typeof(FaultyWriteConverter))] FaultyWrite First, int Second);

public static class FaultyWriteConverter
{
    public static FaultyWrite Read(ref JsonReader reader) => (FaultyWrite)reader.GetInt32();

    public static void Write(ref JsonWriter writer, FaultyWrite value)
    {
        switch (value)
        {
            case FaultyWrite.Two:
                writer.WriteNumber(1);
                writer.WriteNumber(2);
                break;
            case FaultyWrite.TwoStarts:
                writer.WriteNull();
                writer.WriteStartArray();
                writer.WriteEndArray();
                break;
            case FaultyWrite.Half:
                writer.WriteStartArray();
                writer.WriteNull();
                break;
            case FaultyWrite.NameOnly:
                writer.WritePropertyName("a");
                break;
            case FaultyWrite.EndOnly:
                writer.WriteEndObject();
                break;
        }
    }
}

[Json]
public partial class Faulty
{
    [JsonConverter(typeof(OwnMessage))]
    public int Own { get; set; }

    [JsonConverter(typeof(LocatedMessage))]
    public int Located { get; set; }

    [JsonConverter(typeof(OtherException))]
    public int Other { get; set; }

    [JsonConverter(typeof(ReadsNothing))]
    public int Nothing { get; set; }

    [JsonConverter(typeof(ReadsTwo))]
    public int Two { get; set; }

    [JsonConverter(typeof(ReadsHalf))]
    public int Half { get; set; }

    [JsonConverter(typeof(ReadsBeyond))]
    public int Beyond { get; set; }

    [JsonConverter(typeof(HidesError))]
    public int Hidden { get; set; }

    private static class HidesError
    {
        public static int Read(ref JsonReader reader)
        {
            try
            {
                return reader.GetInt32();
            }
            catch (JsonException)
            {
                throw new JsonException("Mine.");
            }
        }

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    private static class OwnMessage
    {
        public static int Read(ref JsonReader reader) => throw new JsonException("Not this.");

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    private static class LocatedMessage
    {
        public static int Read(ref JsonReader reader) => throw new JsonException("Not this.", "$.x", null, null);

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    private static class OtherException
    {
        public static int Read(ref JsonReader reader) => throw new FormatException();

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    private static class ReadsNothing
    {
        public static int Read(ref JsonReader reader) => (int)reader.PeekValueKind();

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    // Takes the member after its own.
    private static class ReadsTwo
    {
        public static int Read(ref JsonReader reader)
        {
            int first = reader.GetInt32();
            return reader.NextProperty() ? reader.GetPropertyName().Length : first;
        }

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    private static class ReadsHalf
    {
        public static int Read(ref JsonReader reader)
        {
            if (reader.PeekValueKind() == JsonValueKind.Array)
                reader.EnterArray();
            else if (reader.EnterObject())
                reader.GetPropertyName();
            return reader.GetInt32();
        }

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    private static class ReadsBeyond
    {
        public static int Read(ref JsonReader reader)
        {
            for (bool more = reader.EnterArray(); more; more = reader.NextItem())
                reader.SkipValue();
            return reader.NextItem() ? 1 : 0;
        }

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }
}

public sealed class Ring
{
    public Ring? Next { get; set; }
}

[Json]
public partial record RingOwner([property: JsonConverter(typeof(RingConverter))] Ring Ring);

public static class RingConverter
{
    public static Ring Read(ref JsonReader reader) => throw new JsonException();

    public static void Write(ref JsonWriter writer, Ring value)
    {
        writer.WriteStartArray();
        if (value.Next is { } next)
            Write(ref writer, next);
        writer.WriteEndArray();
    }
}
