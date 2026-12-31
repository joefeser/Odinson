using System.Text;
using System.Text.Json;

namespace Odinson;

/// <summary>Any JSON value, for when you don't know what is coming.</summary>
/// <remarks>
/// It is the value's own piece of JSON. A property or an item is found by reading that piece from its start, so keep the
/// ones that you need again. The default is no value at all: its <see cref="Kind"/> is undefined.
/// </remarks>
public readonly partial struct JsonValue : IJson<JsonValue>, IEquatable<JsonValue>
{
    // Exactly one value, without white space around it.
    private readonly ReadOnlyMemory<byte> _json;

    private JsonValue(ReadOnlyMemory<byte> json) => _json = json;

    /// <summary>What kind of value this is.</summary>
    public JsonValueKind Kind => new JsonReader(_json.Span).PeekValueKind();

    /// <summary>The items of an array.</summary>
    /// <exception cref="JsonException">This is not an array.</exception>
    public IEnumerable<JsonValue> Items
    {
        get
        {
            new JsonReader(_json.Span).EnterArray();
            return EnumerateItems();
        }
    }

    /// <summary>The properties of an object, in the order of the document.</summary>
    /// <exception cref="JsonException">This is not an object.</exception>
    public IEnumerable<KeyValuePair<string, JsonValue>> Properties
    {
        get
        {
            new JsonReader(_json.Span).EnterObject();
            return EnumerateProperties();
        }
    }

    /// <summary>The property with this name.</summary>
    /// <exception cref="JsonException">This is not an object.</exception>
    /// <exception cref="KeyNotFoundException">There is no such property.</exception>
    public JsonValue this[string name] => TryGetProperty(name, out JsonValue value)
        ? value
        : throw new KeyNotFoundException($"The object has no property '{name}'.");

    /// <summary>The item at this place.</summary>
    /// <exception cref="JsonException">This is not an array.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The array has no such place.</exception>
    public JsonValue this[int index]
    {
        get
        {
            int left = index;
            int position = 0;
            while (TryTakeItem(ref position, out JsonValue item))
            {
                if (left-- == 0)
                    return item;
            }

            throw new ArgumentOutOfRangeException(nameof(index), index, "The array has no such item.");
        }
    }

    /// <summary>Finds a property. Of several with the same name it is the last one.</summary>
    /// <exception cref="JsonException">This is not an object.</exception>
    public bool TryGetProperty(string name, out JsonValue value)
    {
        ArgumentNullException.ThrowIfNull(name);
        ReadOnlySpan<byte> wanted = Encoding.UTF8.GetBytes(name);
        bool isFound = false;
        value = default;
        int position = 0;
        while (true)
        {
            JsonReader reader = Continue(position);
            if (!(position == 0 ? reader.EnterObject() : reader.NextProperty()))
                return isFound;
            bool isWanted = reader.GetPropertyName().SequenceEqual(wanted);
            JsonValue property = Take(ref reader, out position);
            if (!isWanted)
                continue;
            value = property;
            isFound = true;
        }
    }

    /// <summary>The text of a string, or null.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public string? GetString() => new JsonReader(_json.Span).GetString();

    /// <summary>True or false.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public bool GetBoolean() => new JsonReader(_json.Span).GetBoolean();

    /// <summary>An integer.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public int GetInt32() => new JsonReader(_json.Span).GetInt32();

    /// <summary>An integer.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public long GetInt64() => new JsonReader(_json.Span).GetInt64();

    /// <summary>An integer that is not negative.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public ulong GetUInt64() => new JsonReader(_json.Span).GetUInt64();

    /// <summary>A number.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public float GetSingle() => new JsonReader(_json.Span).GetSingle();

    /// <summary>A number.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public double GetDouble() => new JsonReader(_json.Span).GetDouble();

    /// <summary>A number.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public decimal GetDecimal() => new JsonReader(_json.Span).GetDecimal();

    /// <summary>A value of a type with [Json], or null.</summary>
    /// <exception cref="JsonException">This is something else.</exception>
    public T? GetValue<T>()
        where T : IJson<T> => new JsonReader(_json.Span).GetValue<T>();

    /// <summary>Whether both are written with the same JSON, white space inside them included.</summary>
    public bool Equals(JsonValue other) => _json.Span.SequenceEqual(other._json.Span);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is JsonValue other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        hash.AddBytes(_json.Span);
        return hash.ToHashCode();
    }

    /// <summary>The text of a string, and the JSON of everything else as it stood in the document.</summary>
    public override string ToString() => Kind == JsonValueKind.String ? GetString()! : Encoding.UTF8.GetString(_json.Span);

    private IEnumerable<JsonValue> EnumerateItems()
    {
        int position = 0;
        while (TryTakeItem(ref position, out JsonValue item))
            yield return item;
    }

    private IEnumerable<KeyValuePair<string, JsonValue>> EnumerateProperties()
    {
        int position = 0;
        while (TryTakeProperty(ref position, out KeyValuePair<string, JsonValue> property))
            yield return property;
    }

    // The position is behind the item before, or 0 to begin.
    private bool TryTakeItem(ref int position, out JsonValue item)
    {
        JsonReader reader = Continue(position);
        bool any = position == 0 ? reader.EnterArray() : reader.NextItem();
        item = any ? Take(ref reader, out position) : default;
        return any;
    }

    private bool TryTakeProperty(ref int position, out KeyValuePair<string, JsonValue> property)
    {
        property = default;
        JsonReader reader = Continue(position);
        if (!(position == 0 ? reader.EnterObject() : reader.NextProperty()))
            return false;
        string name = reader.ReadKey();
        reader.ThrowIfFailed();
        property = new(name, Take(ref reader, out position));
        return true;
    }

    private JsonReader Continue(int position) => new(_json.Span, depth: position == 0 ? 0 : 1, position);

    private JsonValue Take(ref JsonReader reader, out int position)
    {
        Range range = reader.ReadRange();
        reader.ThrowIfFailed();
        position = range.End.Value;
        return new JsonValue(_json[range]);
    }
}
