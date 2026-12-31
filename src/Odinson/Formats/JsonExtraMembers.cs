using System.ComponentModel;
using System.Text;
using System.Text.Unicode;

namespace Odinson.Formats;

/// <summary>For generated code: the members that a type does not know but keeps.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonExtraMembers
{
    /// <summary>Reads the value that comes next and keeps it under this name.</summary>
    public static void Read(ref JsonReader reader, scoped ReadOnlySpan<byte> name, ref Dictionary<string, JsonValue>? members)
    {
        if (!Utf8.IsValid(name))
            reader.FailName();
        JsonValue value = JsonValue.ReadJson(ref reader);
        if (!reader.Failed)
            (members ??= [])[Encoding.UTF8.GetString(name)] = value;
    }

    /// <summary>Adds the members to those that a new object already has.</summary>
    public static void Add(Dictionary<string, JsonValue> members, IDictionary<string, JsonValue> present)
    {
        foreach ((string name, JsonValue value) in members)
            present[name] = value;
    }

    /// <summary>Writes the members after those of the type.</summary>
    public static void Write(ref JsonWriter writer, IEnumerable<KeyValuePair<string, JsonValue>>? members, bool isFirst)
    {
        if (members is null)
            return;
        foreach ((string name, JsonValue value) in members)
        {
            if (!isFirst)
                writer.PutRaw(","u8);
            isFirst = false;
            writer.PutString(name);
            writer.PutRaw(":"u8);
            value.WriteJson(ref writer);
        }
    }
}
