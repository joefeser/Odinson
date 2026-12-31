using System.Globalization;
using System.Text.Json;
using Odinson.Reading;

namespace Odinson.Tests.Reading;

// Shows a whole document as text, once read by Odinson and once by System.Text.Json, so that two readings can be compared.
internal static class DocumentText
{
    public static string Read(ref JsonReader reader)
    {
        if (reader.TryReadNull())
            return "null";

        // A copy looks ahead, as the reader itself never says what comes next.
        JsonReader probe = reader;
        if (IsObject(probe))
        {
            var members = new List<string>();
            for (bool more = reader.StartObject(); more; more = reader.NextMember())
                members.Add($"{reader.ReadKey()}:{Read(ref reader)}");
            return $"{{{string.Join(',', members)}}}";
        }

        if (IsArray(probe))
        {
            var elements = new List<string>();
            for (bool more = reader.StartArray(); more; more = reader.NextElement())
                elements.Add(Read(ref reader));
            return $"[{string.Join(',', elements)}]";
        }

        if (IsString(probe))
            return $"'{reader.ReadString()}'";
        return IsBoolean(probe) ? reader.ReadBoolean().ToString() : Show(reader.ReadDouble());
    }

    public static string Read(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => $"{{{string.Join(',', element.EnumerateObject().Select(static member => $"{member.Name}:{Read(member.Value)}"))}}}",
        JsonValueKind.Array => $"[{string.Join(',', element.EnumerateArray().Select(Read))}]",
        JsonValueKind.String => $"'{element.GetString()}'",
        JsonValueKind.Number => Show(element.GetDouble()),
        JsonValueKind.Null => "null",
        _ => element.GetBoolean().ToString(),
    };

    private static string Show(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static bool IsObject(JsonReader probe)
    {
        probe.StartObject();
        return probe.Error != JsonError.UnexpectedByte;
    }

    private static bool IsArray(JsonReader probe)
    {
        probe.StartArray();
        return probe.Error != JsonError.UnexpectedByte;
    }

    private static bool IsString(JsonReader probe)
    {
        probe.ReadString();
        return probe.Error != JsonError.UnexpectedByte;
    }

    private static bool IsBoolean(JsonReader probe)
    {
        probe.ReadBoolean();
        return !probe.Failed;
    }
}
