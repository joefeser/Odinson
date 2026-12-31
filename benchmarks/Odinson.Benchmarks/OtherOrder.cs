using System.Text;
using System.Text.Json;

namespace Odinson.Benchmarks;

// The same document with the members of each object in another order, as a different program would write it.
internal static class OtherOrder
{
    public static byte[] Of(ReadOnlyMemory<byte> json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        using var output = new MemoryStream();
        using (var writer = new Utf8JsonWriter(output))
            Write(writer, document.RootElement);
        return output.ToArray();
    }

    private static void Write(Utf8JsonWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (JsonProperty member in value.EnumerateObject().OrderBy(static member => Hash(member.Name)))
                {
                    writer.WritePropertyName(member.Name);
                    Write(writer, member.Value);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (JsonElement element in value.EnumerateArray())
                    Write(writer, element);
                writer.WriteEndArray();
                break;
            default:
                // As it stands. WriteTo would escape more characters, and then more than the order would differ.
                writer.WriteRawValue(value.GetRawText(), skipInputValidation: true);
                break;
        }
    }

    private static uint Hash(string name) => Encoding.UTF8.GetBytes(name).Aggregate(2166136261, static (hash, value) => (hash ^ value) * 16777619);
}
