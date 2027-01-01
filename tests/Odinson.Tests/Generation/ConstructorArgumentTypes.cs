using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Constructors with parameters whose members have a condition: the last one, one before another of its type, and one between others.
[Json]
public partial record LastArgument(string Name, [property: JsonIgnore] int Count = 3);

[Json]
public partial record FirstArgument([property: JsonIgnore] int Count = 3, int Size = 4);

[Json]
public partial record MiddleArgument(string Name, [property: JsonIgnore] int Count = 3, int Size = 4);

[Json]
public partial record LastReadArgument(string Name, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)] int Count = 3);

[Json]
public partial record FirstReadArgument([property: JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)] int Count = 3, int Size = 4);

[Json]
public partial record MiddleReadArgument(string Name, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenReading)] int Count = 3, int Size = 4);

// Parameters without default values, of types that Odinson can't read too.
[Json]
public partial record PlainArguments([property: JsonIgnore] object? Tag, int Size, [property: JsonIgnore] int Count, [property: JsonIgnore] DateTime Time, string Name);

[Json]
public partial record ManyArguments([property: JsonIgnore] string Text = "a\"b", [property: JsonIgnore] char Letter = 'c', [property: JsonIgnore] DayOfWeek Day = DayOfWeek.Friday,
    [property: JsonIgnore] long? Maybe = 5, [property: JsonIgnore] long? Nothing = null, [property: JsonIgnore] double Number = 1.5, [property: JsonIgnore] TimeSpan Time = default,
    string @class = "x", [property: JsonIgnore] bool @event = true);

// The shorter constructor would fit the members that are read.
[Json]
public partial class TwoConstructors
{
    public TwoConstructors(string name) => Used = $"short {name}";

    [JsonConstructor]
    public TwoConstructors(string name, string? note = null, int count = 3) => (Name, Used) = (name, $"long {name} {note} {count}");

    public string? Name { get; }

    [JsonIgnore]
    public string? Note => null;

    [JsonIgnore]
    public int Count => 0;

    [JsonIgnore]
    public string Used { get; }
}
