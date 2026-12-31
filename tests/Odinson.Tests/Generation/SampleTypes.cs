using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

public enum Color
{
    Red = 1,
    Green,
    Blue = 40,
}

public enum Small : byte
{
    None,
    All = 255,
}

[Json]
public partial class Scalars
{
    public bool Boolean { get; set; }
    public sbyte SByte { get; set; }
    public short Int16 { get; set; }
    public int Int32 { get; set; }
    public long Int64 { get; set; }
    public byte Byte { get; set; }
    public ushort UInt16 { get; set; }
    public uint UInt32 { get; set; }
    public ulong UInt64 { get; set; }
    public float Single { get; set; }
    public double Double { get; set; }
    public decimal Decimal { get; set; }
    public string? Text { get; set; }
    public char Letter { get; set; } = 'x';
    public Color Color { get; set; }
    public Small Small { get; set; }
}

[Json]
public partial class Texts
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public DateTimeOffset AtOffset { get; set; }
    public DateOnly Day { get; set; }
    public TimeOnly Time { get; set; }
    public TimeSpan Span { get; set; }
    public byte[]? Bytes { get; set; }
    public Uri? Link { get; set; }
    public Version? Version { get; set; }
}

[Json]
public partial class Nullables
{
    public int? Number { get; set; }
    public bool? Flag { get; set; }
    public Color? Color { get; set; }
    public Guid? Id { get; set; }
    public Point? Point { get; set; }
    public decimal? Price { get; set; }
}

[Json]
public partial struct Point
{
    public int X { get; set; }
    public int Y { get; set; }
}

[Json]
public partial record Line(string Sku, int Quantity, decimal Price = 1.5m, string? Note = "none", Color Color = Color.Green);

[Json]
public partial record Order(string Id, List<Line> Lines)
{
    public Customer? Customer { get; init; }
    public string? Comment { get; set; }
    public required int Number { get; init; }
}

[Json]
public partial class Customer
{
    [JsonPropertyName("full-name")]
    public string Name { get; set; } = "nobody";

    [JsonIgnore]
    public string Secret { get; set; } = "secret";

    [JsonInclude]
    public int Field;

    public int NotIncluded;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Nick { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Age { get; set; }

    [JsonRequired]
    public int Key { get; set; }

    [JsonPropertyOrder(-1)]
    public int First { get; set; }

    public int Calculated => Key * 2;
}

[Json]
public partial class Collections
{
    public int[]? Numbers { get; set; }
    public string?[]? Names { get; set; }
    public List<Point>? Points { get; set; }
    public IReadOnlyList<double>? Doubles { get; set; }
    public IEnumerable<int?>? Maybe { get; set; }
    public HashSet<string>? Set { get; set; }
    public int[][]? Jagged { get; set; }
    public Dictionary<string, int>? Counts { get; set; }
    public Dictionary<int, string?>? ByNumber { get; set; }
    public Dictionary<ushort, int>? ByUnsigned { get; set; }
    public IReadOnlyDictionary<string, List<Line>>? Lines { get; set; }
}

[Json]
public partial class Leading
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? A { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? B { get; set; }

    public int C { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Point D { get; set; }
}

[Json]
public partial class OnlyOptional
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? A { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int B { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? C { get; set; }
}

[Json]
public partial class Empty;

[Json]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public partial class Strict
{
    public int A { get; set; }
}

public class Base
{
    public int Inherited { get; set; }
    public virtual string? Shared { get; set; }
}

[Json]
public partial class Derived : Base
{
    public int Own { get; set; }
    public override string? Shared { get; set; }
}

[Json]
public partial class DerivedFromJson : Customer
{
    public int More { get; set; }
}

[Json]
public partial class Node
{
    public int Value { get; set; }
    public Node? Next { get; set; }
    public List<Node>? Children { get; set; }
}

[Json]
public partial class Chooses
{
    public Chooses(int a) => A = a;

    [JsonConstructor]
    private Chooses(int a, string? b) => (A, B) = (a, b);

    public int A { get; }
    public string? B { get; }
    public int C { get; set; } = 7;
}

[Json]
public partial class Escaped
{
    [JsonPropertyName("a\"b\\c<é>😀")]
    public int A { get; set; }

    public int @class { get; set; }

    public int Größe { get; set; }
}

public static partial class Outer
{
    [Json]
    internal partial record struct Inner(int A, string? B);
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Camel
{
    public int OrderId { get; set; }
    public int URLValue { get; set; }
    public int ID { get; set; }

    [JsonPropertyName("Kept")]
    public int Renamed { get; set; }
}

[Json]
public partial class Defaults
{
    public string Name { get; init; } = "unnamed";
    public int Count { get; init; } = 3;
    public List<int> Items { get; set; } = [1, 2];
}

[Json]
public partial record struct Spot(int X)
{
    public string Name { get; init; } = "spot";
}

public abstract class Named
{
    public string Name { get; init; } = "base";
}

[Json]
public partial class DerivedInit : Named
{
    public required int Must { get; set; }
}

// Remembers what its setters were called with.
[Json]
public partial class Observed
{
    internal static AsyncLocal<List<string>> Seen { get; } = new();

    public int Number { get => 0; set => Add(value); }

    public string? Text { get => null; set => Add(value); }

    public bool Flag { get => false; set => Add(value); }

    private static void Add(object? value) => Seen.Value!.Add($"{value}");
}
