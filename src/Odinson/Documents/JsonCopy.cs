using System.Text.Json;
using Odinson.Writing;

namespace Odinson.Documents;

// Writes a value as it is read, the way the values of the generated types are written: without white space, and with the
// same characters escaped. Numbers stay as they are.
internal static class JsonCopy
{
    public static void Write(ReadOnlySpan<byte> json, ref JsonWriter writer)
    {
        if (json.IsEmpty)
        {
            writer.Fail(new InvalidOperationException("A JsonValue without a value can't be written."));
            return;
        }

        var reader = new JsonReader(json);
        CopyValue(ref reader, ref writer);

        // The value is known to be JSON, but nobody has looked into its strings yet.
        if (reader.Failed)
            writer.Fail(new JsonException("A JsonValue holds text that is not valid UTF-8 or half of a surrogate pair."));
    }

    private static void CopyValue(ref JsonReader reader, ref JsonWriter writer)
    {
        switch (reader.PeekValueKind())
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                for (bool more = reader.StartObject(); more; more = reader.NextMember())
                {
                    writer.WriteUtf8(reader.ReadName());
                    writer.PutRaw(":"u8);
                    CopyValue(ref reader, ref writer);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                for (bool more = reader.StartArray(); more; more = reader.NextElement())
                    CopyValue(ref reader, ref writer);
                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteUtf8(reader.ReadText());
                break;
            default:
                writer.WriteRaw(reader.ReadRaw());
                break;
        }
    }
}
