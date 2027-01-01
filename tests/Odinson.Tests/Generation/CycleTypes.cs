using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Refers to others in every way that a member can.
[Json]
public partial class Place
{
    public int Id { get; set; }
    public Place? Next { get; set; }
    public List<Place?>? Near { get; set; }
    public Dictionary<string, Place?>? Roads { get; set; }
    public Place?[]? Views { get; set; }

    [JsonIgnore]
    public Place? Behind { get; set; }
}

// The same, where a cycle is null.
[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Town
{
    public int Id { get; set; }
    public Town? Next { get; set; }
    public List<Town?>? Near { get; set; }
    public Dictionary<string, Town?>? Roads { get; set; }
    public Town?[]? Views { get; set; }
    public List<List<Town?>>? Groups { get; set; }
    public ISet<Town>? Friends { get; set; }
    public Way Way { get; set; }
    public Way? Detour { get; set; }
    public List<Way>? Ways { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Town? Capital { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public List<Town?>? Suburbs { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Way? Tunnel { get; set; }

    // It can't be part of a cycle, so it needs no setting.
    public Spot? Center { get; set; }

    // Two that are equal are still two.
    public override bool Equals(object? obj) => obj is Town;

    public override int GetHashCode() => 0;
}

// A value has no identity, but what it holds has.
[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial record struct Way(int Length, Town? To, List<Town?>? Stops);

[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
[JsonDerivedType(typeof(Folder), "folder")]
[JsonDerivedType(typeof(Link))]
public abstract partial class Entry
{
    public Entry? Parent { get; set; }
}

[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Folder : Entry
{
    public List<Entry>? Entries { get; set; }
}

[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Link : Entry
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Entry? Target { get; set; }
}

// Its other half comes through a converter.
[Json(ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class Half
{
    public int Id { get; set; }

    [JsonConverter(typeof(OtherHalfConverter))]
    public Half? Other { get; set; }
}

public static class OtherHalfConverter
{
    public static Half? Read(ref JsonReader reader)
    {
        reader.SkipValue();
        return null;
    }

    public static void Write(ref JsonWriter writer, Half? value)
    {
        writer.WriteStartArray();
        writer.WriteValue(value);
        writer.WriteNumber(1);
        writer.WriteEndArray();
    }
}
