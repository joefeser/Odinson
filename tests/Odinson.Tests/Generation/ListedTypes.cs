using System.Text.Json.Serialization;
using Odinson.Tests.Generation;

[assembly: Json(typeof(Page<Stop>))]
[assembly: Json(typeof(Page<int>))]
[assembly: Json(typeof(Page<Page<Stop>>))]
[assembly: Json(typeof(Stop))]
[assembly: Json(typeof(Entry<string, Stop>))]
[assembly: Json(typeof(Entry<long?, List<decimal>>))]
[assembly: Json(typeof(Both<Stop>))]
[assembly: Json(typeof(Shelf<int>.Box<string>))]
[assembly: Json(typeof(StopPage))]
[assembly: Json(typeof(Styled<DayOfWeek>), PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[assembly: Json(typeof(Branch<int>), ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
[assembly: Json(typeof(List<Stop>))]
[assembly: Json(typeof(List<Line>))]
[assembly: Json(typeof(List<int>))]
[assembly: Json(typeof(IReadOnlyList<Page<Stop>>))]
[assembly: Json(typeof(HashSet<string>))]
[assembly: Json(typeof(Dictionary<string, Stop>))]
[assembly: Json(typeof(IReadOnlyDictionary<int, List<Stop?>>))]
[assembly: Json(typeof(List<DayOfWeek>), UseStringEnumConverter = true)]
[assembly: Json(typeof(Odinson.Tests.Generation.Far.Stop))]
[assembly: Json(typeof(List<Odinson.Tests.Generation.Far.Stop>))]
[assembly: Json(typeof(PageOfStop))]

namespace Odinson.Tests.Generation
{
    // None of them is partial, as if they were somebody else's.
    public class Page<T>
    {
        public T[]? Items { get; init; }

        public int Next { get; init; } = 3;

        public T? First { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Note { get; set; }
    }

    public sealed class Stop
    {
        [JsonPropertyName("n")]
        public string? Name { get; set; }

        [JsonRequired]
        public double At { get; set; }

        [JsonIgnore]
        public object? Tag { get; set; }
    }

    public sealed record Entry<TKey, TValue>(TKey Key, TValue Value)
        where TValue : class
    {
        public required bool IsNew { get; init; }

        public DateOnly Day { get; init; }
    }

    public struct Both<T>
        where T : notnull, new()
    {
        public T? Left { get; init; }

        public T? Right { get; set; }
    }

    public static class Shelf<TOuter>
        where TOuter : struct, IComparable<TOuter>
    {
        public class Box<TInner>
        {
            public TOuter Number { get; init; }

            public Dictionary<string, TInner>? Names { get; init; }
        }
    }

    // Its init-only members are those of a generic base.
    public class StopPage : Page<Stop>
    {
        public long Total { get; init; }
    }

    public class Styled<T>
    {
        public T? FirstValue { get; set; }

        public List<T>? AllValues { get; set; }
    }

    public class Branch<T>
    {
        public T? Value { get; set; }

        public List<Branch<T>>? Parts { get; set; }

        public Branch<T>? Parent { get; set; }
    }

    // Its methods would be in a class of the same name as those of Page<Stop>.
    public class PageOfStop
    {
        public int Number { get; set; }
    }

    // Written as an array of its pages, by a converter that calls a listed type's methods.
    [JsonConverter(typeof(PackConverter))]
    public sealed record Pack(List<Page<Stop>?> Pages);

    internal static class PackConverter
    {
        public static Pack Read(ref JsonReader reader)
        {
            List<Page<Stop>?> pages = [];
            for (bool more = reader.EnterArray(); more; more = reader.NextItem())
                pages.Add(Page<Stop>.ReadJson(ref reader));
            return new(pages);
        }

        public static void Write(ref JsonWriter writer, Pack value)
        {
            writer.WriteStartArray();
            foreach (Page<Stop>? page in value.Pages)
            {
                if (page is null)
                    writer.WriteNull();
                else
                    page.WriteJson(ref writer);
            }

            writer.WriteEndArray();
        }
    }

    [Json]
    public partial class Journey
    {
        public Pack? Pack { get; set; }

        public int After { get; set; }
    }

    [Json]
    public partial class Trip
    {
        public Page<Stop>? Stops { get; set; }

        public List<Page<int>?>? Numbers { get; set; }

        public Dictionary<string, Both<Stop>>? Sides { get; set; }

        public Both<Stop>? Maybe { get; set; }

        [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
        public List<int>? Texts { get; set; }
    }

    // A marked type with a generic base.
    [Json]
    public partial class MarkedPage : Page<Line>;

    [JsonSerializable(typeof(Page<Stop>))]
    [JsonSerializable(typeof(Page<int>), TypeInfoPropertyName = "PageOfNumber")]
    [JsonSerializable(typeof(Page<Page<Stop>>), TypeInfoPropertyName = "PageOfPage")]
    [JsonSerializable(typeof(Entry<string, Stop>), TypeInfoPropertyName = "NamedStop")]
    [JsonSerializable(typeof(Entry<long?, List<decimal>>), TypeInfoPropertyName = "NumberedPrices")]
    [JsonSerializable(typeof(Both<Stop>))]
    [JsonSerializable(typeof(Shelf<int>.Box<string>))]
    [JsonSerializable(typeof(StopPage))]
    [JsonSerializable(typeof(List<Stop>))]
    [JsonSerializable(typeof(List<int>))]
    [JsonSerializable(typeof(IReadOnlyList<Page<Stop>>))]
    [JsonSerializable(typeof(HashSet<string>))]
    [JsonSerializable(typeof(Dictionary<string, Stop>))]
    [JsonSerializable(typeof(IReadOnlyDictionary<int, List<Stop?>>))]
    internal sealed partial class ListedContext : JsonSerializerContext;
}

namespace Odinson.Tests.Generation.Far
{
    public class Stop
    {
        public int Zone { get; set; }
    }
}
