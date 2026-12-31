using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using StjReader = System.Text.Json.Utf8JsonReader;
using StjWriter = System.Text.Json.Utf8JsonWriter;

namespace Odinson.Tests.Generation;

// Each converter has a version for System.Text.Json too, which says what is right.
[JsonConverter(typeof(MoneyConverter))]
public readonly record struct Money(decimal Amount, string Currency);

public sealed class MoneyConverter : JsonConverter<Money>
{
    public static Money Read(ref JsonReader reader) => Parse(reader.GetString());

    public static void Write(ref JsonWriter writer, Money value) => writer.WriteString(Format(value));

    public override Money Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(reader.GetString());

    public override void Write(StjWriter writer, Money value, JsonSerializerOptions options) => writer.WriteStringValue(Format(value));

    private static string Format(Money value) => string.Create(CultureInfo.InvariantCulture, $"{value.Amount} {value.Currency}");

    private static Money Parse(string? text)
    {
        string[] parts = text?.Split(' ') ?? [];
        return parts.Length == 2 && decimal.TryParse(parts[0], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount)
            ? new Money(amount, parts[1])
            : throw new JsonException();
    }
}

[JsonConverter(typeof(ShapeConverter))]
public sealed class Shape
{
    public string? Name { get; set; }

    public List<double> Sides { get; } = [];

    public Point Corner { get; set; } = new();
}

public sealed class ShapeConverter : JsonConverter<Shape>
{
    public static Shape Read(ref JsonReader reader)
    {
        var shape = new Shape();
        for (bool more = reader.EnterObject(); more; more = reader.NextProperty())
        {
            ReadOnlySpan<byte> name = reader.GetPropertyName();
            if (name.SequenceEqual("name"u8))
            {
                shape.Name = reader.GetString();
            }
            else if (name.SequenceEqual("sides"u8))
            {
                shape.Sides.Clear();
                for (bool next = reader.EnterArray(); next; next = reader.NextItem())
                    shape.Sides.Add(reader.GetDouble());
            }
            else if (name.SequenceEqual("corner"u8))
            {
                shape.Corner = reader.GetValue<Point>();
            }
            else
            {
                reader.SkipValue();
            }
        }

        return shape;
    }

    public static void Write(ref JsonWriter writer, Shape value)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteString(value.Name);
        writer.WritePropertyName("sides");
        writer.WriteStartArray();
        foreach (double side in value.Sides)
            writer.WriteNumber(side);
        writer.WriteEndArray();
        writer.WritePropertyName("corner");
        writer.WriteValue(value.Corner);
        writer.WriteEndObject();
    }

    public override Shape Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException();
        var shape = new Shape();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            string? name = reader.GetString();
            reader.Read();
            switch (name)
            {
                case "name":
                    shape.Name = reader.TokenType is JsonTokenType.String or JsonTokenType.Null ? reader.GetString() : throw new JsonException();
                    break;
                case "sides":
                    if (reader.TokenType != JsonTokenType.StartArray)
                        throw new JsonException();
                    shape.Sides.Clear();
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                        shape.Sides.Add(reader.TokenType == JsonTokenType.Number ? reader.GetDouble() : throw new JsonException());
                    break;
                case "corner":
                    shape.Corner = JsonSerializer.Deserialize<Point>(ref reader, options);
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        return shape;
    }

    public override void Write(StjWriter writer, Shape value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("name", value.Name);
        writer.WriteStartArray("sides");
        foreach (double side in value.Sides)
            writer.WriteNumberValue(side);
        writer.WriteEndArray();
        writer.WritePropertyName("corner");
        JsonSerializer.Serialize(writer, value.Corner, options);
        writer.WriteEndObject();
    }
}

public sealed class SecondsConverter : JsonConverter<DateTime>
{
    public static DateTime Read(ref JsonReader reader) => DateTime.UnixEpoch.AddSeconds(reader.GetInt32());

    public static void Write(ref JsonWriter writer, in DateTime value) => writer.WriteNumber((long)(value - DateTime.UnixEpoch).TotalSeconds);

    public override DateTime Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        DateTime.UnixEpoch.AddSeconds(reader.TokenType == JsonTokenType.Number ? reader.TryGetInt32(out int seconds) ? seconds : throw new JsonException() : throw new JsonException());

    public override void Write(StjWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteNumberValue((long)(value - DateTime.UnixEpoch).TotalSeconds);
}

// For the whole list, and for null inside a struct.
public sealed class JoinedConverter : JsonConverter<List<string>>
{
    public static List<string> Read(ref JsonReader reader) => [.. reader.GetString()!.Split(',')];

    public static void Write(ref JsonWriter writer, List<string> value) => writer.WriteString(string.Join(',', value).AsSpan());

    public override List<string> Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        [.. (reader.TokenType == JsonTokenType.String ? reader.GetString()! : throw new JsonException()).Split(',')];

    public override void Write(StjWriter writer, List<string> value, JsonSerializerOptions options) => writer.WriteStringValue(string.Join(',', value));
}

public sealed class OptionalNumberConverter : JsonConverter<int>
{
    public static int Read(ref JsonReader reader) => reader.TryGetNull() ? -1 : reader.PeekValueKind() == JsonValueKind.True ? ReadTrue(ref reader) : reader.GetInt32();

    public static void Write(ref JsonWriter writer, int value)
    {
        if (value == -1)
            writer.WriteNull();
        else if (value == 1)
            writer.WriteBoolean(true);
        else
            writer.WriteNumber(value);
    }

    public override int Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Null => -1,
        JsonTokenType.True => 1,
        JsonTokenType.Number when reader.TryGetInt32(out int number) => number,
        _ => throw new JsonException(),
    };

    public override void Write(StjWriter writer, int value, JsonSerializerOptions options)
    {
        if (value == -1)
            writer.WriteNullValue();
        else if (value == 1)
            writer.WriteBooleanValue(true);
        else
            writer.WriteNumberValue(value);
    }

    private static int ReadTrue(ref JsonReader reader) => reader.GetBoolean() ? 1 : 0;
}

// Reads and writes values that have converters themselves, and goes on after them.
public sealed class CrateConverter : JsonConverter<Crate>
{
    public static Crate Read(ref JsonReader reader)
    {
        ConvertedRecord? first = null;
        ConvertedRecord? second = null;
        for (bool more = reader.EnterArray(); more; more = reader.NextItem())
            (first, second) = (second, reader.GetValue<ConvertedRecord>());
        return new Crate(first, second);
    }

    public static void Write(ref JsonWriter writer, Crate value)
    {
        writer.WriteStartArray();
        writer.WriteValue(value.First);
        writer.WriteValue(value.Second);
        writer.WriteEndArray();
    }

    public override Crate Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
            throw new JsonException();
        ConvertedRecord? first = null;
        ConvertedRecord? second = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            (first, second) = (second, JsonSerializer.Deserialize<ConvertedRecord>(ref reader, options));
        return new Crate(first, second);
    }

    public override void Write(StjWriter writer, Crate value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        JsonSerializer.Serialize(writer, value.First, options);
        JsonSerializer.Serialize(writer, value.Second, options);
        writer.WriteEndArray();
    }
}

public sealed record Crate(ConvertedRecord? First, ConvertedRecord? Second);

[Json]
public partial record Store([property: JsonConverter(typeof(CrateConverter))] Crate Crate, Money Last);

[Json]
public partial class Converted
{
    public Money Price { get; set; }
    public Money? Discount { get; set; }
    public List<Money>? Parts { get; set; }
    public Dictionary<string, Shape?>? Shapes { get; set; }
    public Shape? Outline { get; set; }

    [JsonConverter(typeof(SecondsConverter))]
    public DateTime At { get; set; }

    [JsonConverter(typeof(SecondsConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? Until { get; set; }

    public DateTime Plain { get; set; }

    [JsonConverter(typeof(JoinedConverter))]
    public List<string>? Tags { get; set; }

    [JsonConverter(typeof(OptionalNumberConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Number { get; set; }
}

[Json]
public partial record ConvertedRecord([property: JsonConverter(typeof(OptionalNumberConverter))] int Count, Money Price);

// The example of the documentation.
[JsonConverter(typeof(CelsiusConverter))]
public readonly record struct Celsius(double Degrees);

public static class CelsiusConverter
{
    public static Celsius Read(ref JsonReader reader) => new(reader.GetDouble());

    public static void Write(ref JsonWriter writer, Celsius value) => writer.WriteNumber(value.Degrees);
}

[Json]
public partial record Weather(string City, Celsius Temperature, Celsius? Yesterday);

// An enum as "#" and its number, which no other format looks like.
public sealed class DayNumberConverter : JsonConverter<DayOfWeek>
{
    public static DayOfWeek Read(ref JsonReader reader) => (DayOfWeek)Parse(reader.GetString());

    public static void Write(ref JsonWriter writer, DayOfWeek value) => writer.WriteString($"#{(int)value}");

    public override DayOfWeek Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options) => (DayOfWeek)Parse(reader.GetString());

    public override void Write(StjWriter writer, DayOfWeek value, JsonSerializerOptions options) => writer.WriteStringValue($"#{(int)value}");

    internal static int Parse(string? text) => text is ['#', .. var digits] && int.TryParse(digits, CultureInfo.InvariantCulture, out int number) ? number : throw new JsonException();
}

public sealed class ScaleConverter : JsonConverter<Scale>
{
    public static Scale Read(ref JsonReader reader) => (Scale)DayNumberConverter.Parse(reader.GetString());

    public static void Write(ref JsonWriter writer, Scale value) => writer.WriteString($"#{(int)value}");

    public override Scale Read(ref StjReader reader, Type typeToConvert, JsonSerializerOptions options) => (Scale)DayNumberConverter.Parse(reader.GetString());

    public override void Write(StjWriter writer, Scale value, JsonSerializerOptions options) => writer.WriteStringValue($"#{(int)value}");
}
