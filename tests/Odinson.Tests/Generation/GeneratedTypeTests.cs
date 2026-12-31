using System.Text.Json;

namespace Odinson.Tests.Generation;

public sealed class GeneratedTypeTests
{
    [Fact]
    public void Scalar() => Judge.Everything(new Scalars
    {
        Boolean = true, SByte = -128, Int16 = short.MinValue, Int32 = int.MaxValue, Int64 = long.MinValue, Byte = 255, UInt16 = ushort.MaxValue,
        UInt32 = uint.MaxValue, UInt64 = ulong.MaxValue, Single = 0.1f, Double = -1.5e300, Decimal = 1.50m, Text = "a\"<é\n", Letter = 'é', Color = Color.Blue, Small = Small.All,
    });

    [Fact]
    public void Text() => Judge.Everything(new Texts
    {
        Id = Guid.Parse("a1b2c3d4-0001-0002-0003-000000000004"), At = new DateTime(2026, 2, 28, 13, 5, 7, 120, DateTimeKind.Utc),
        AtOffset = new DateTimeOffset(2026, 2, 28, 13, 5, 7, TimeSpan.FromHours(-3.5)), Day = new DateOnly(2024, 2, 29), Time = new TimeOnly(23, 59, 1),
        Span = TimeSpan.FromSeconds(-90000.5), Bytes = [1, 2, 250], Link = new Uri("https://example.org/a?b=c"), Version = new Version(1, 2, 3),
    });

    [Fact]
    public void Nullable()
    {
        Judge.Everything(new Nullables());
        Judge.Everything(new Nullables { Number = 0, Flag = false, Color = Color.Red, Id = Guid.Empty, Point = new Point { X = 1 }, Price = 0.0m });
    }

    [Fact]
    public void Record()
    {
        Judge.Everything(new Line("a", 2));
        Judge.Everything(new Order("o1", [new("a", 1), new("b", 2, 3m, null, Color.Red)]) { Number = 5, Customer = new Customer { Key = 1 }, Comment = "c" });
        Judge.Everything(new Outer.Inner(3, "x"));
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"Sku":"a"}""")]
    [InlineData("""{"Sku":null,"Quantity":3}""")]
    [InlineData("""{"Quantity":3,"Quantity":4,"Sku":"a","Sku":"b"}""")]
    [InlineData("""{"Quantity":null}""")]
    [InlineData("""{"quantity":3}""")]
    [InlineData("""{"Unknown":{"Quantity":[1,2]},"Quantity":3}""")]
    [InlineData("""null""")]
    [InlineData("""[]""")]
    [InlineData("""{"Quantity":3} x""")]
    public void RecordIn(string json) => Judge.Read<Line>(json);

    [Theory]
    [InlineData("""{"Id":"a","Lines":[],"Number":1}""")]
    [InlineData("""{"Id":"a","Lines":[]}""")]
    [InlineData("""{"Number":1}""")]
    [InlineData("""{"Number":1,"Customer":{}}""")]
    [InlineData("""{"Number":1,"Customer":{"Key":2,"Secret":"seen","NotIncluded":3,"Calculated":9,"Field":4}}""")]
    [InlineData("""{"Number":1,"Lines":[null,{"Sku":"a"}]}""")]
    [InlineData("""{"Number":1,"Comment":"a","Comment":null}""")]
    [InlineData("""{"Id":"a","Lines":[],"Lines":null,"Id":"b","Lines":[{}],"Number":1}""")]
    [InlineData("""{"Id":"a","Line":[],"Lines" :[],"Customer":null,"Number":1}""")]
    [InlineData("""{"Id":"a","Lines":[],"Customer":null,"Comment":"c","Number":1 ,"Id":"b"}""")]
    [InlineData("""{"Id":"a",,"Lines":[],"Number":1}""")]
    [InlineData("""{"Id":"a","Lines":[],"Customer":null,"Comment":"c",}""")]
    [InlineData("""{"Id":"a","Lines":[],"Customer":null,"Comment":"c","Number":}""")]
    [InlineData("""{"Id":1,"Lines":[],"Number":1}""")]
    public void OrderIn(string json) => Judge.Read<Order>(json);

    [Fact]
    public void Attribute()
    {
        Judge.Everything(new Customer { Name = "n", Field = 3, Nick = "k", Age = 9, Key = 4, First = 1 });
        Judge.Everything(new Customer { Nick = null, Age = 0 });
    }

    [Fact]
    public void Collection()
    {
        Judge.Everything(new Collections());
        Judge.Everything(new Collections
        {
            Numbers = [1, 2, 3, 4, 5], Names = ["a", null], Points = [new(), new() { X = 1, Y = -1 }], Doubles = [0.5], Maybe = [null, 1], Set = ["x", "y"],
            Jagged = [[1], [], [2, 3]], Counts = new() { ["a"] = 1, ["é\""] = 2 }, ByNumber = new() { [-5] = "a", [int.MaxValue] = null }, ByUnsigned = new() { [0] = 1, [ushort.MaxValue] = 2 },
            Lines = new Dictionary<string, List<Line>> { ["l"] = [new("s", 1)], ["none"] = [] },
        });
    }

    [Theory]
    [InlineData("""{"Numbers":[]}""")]
    [InlineData("""{"Numbers":[1,]}""")]
    [InlineData("""{"Numbers":[null]}""")]
    [InlineData("""{"Counts":{"a":1,"a":2}}""")]
    [InlineData("""{"Counts":{"a":null}}""")]
    [InlineData("""{"Set":["a","a","b"]}""")]
    [InlineData("""{"ByNumber":{"1":"a"," 1":"b"}}""")]
    [InlineData("""{"ByNumber":{"01":"a"}}""")]
    [InlineData("""{"ByNumber":{"+1":"a"}}""")]
    [InlineData("""{"ByNumber":{"-0":"a"}}""")]
    [InlineData("""{"ByNumber":{"1.0":"a"}}""")]
    [InlineData("""{"ByNumber":{"":"a"}}""")]
    [InlineData("""{"ByNumber":{"2147483648":"a"}}""")]
    [InlineData("""{"ByNumber":{"-2147483648":"a"}}""")]
    [InlineData("""{"ByNumber":{"\u0031":"a"}}""")]
    [InlineData("""{"ByNumber":[]}""")]
    [InlineData("""{"ByUnsigned":{"65535":1,"\u0030":2}}""")]
    [InlineData("""{"ByUnsigned":{"65536":1}}""")]
    [InlineData("""{"ByUnsigned":{"-1":1}}""")]
    [InlineData("""{"ByUnsigned":{"1x":1}}""")]
    [InlineData("""{"Jagged":[[1],null]}""")]
    public void CollectionIn(string json) => Judge.Read<Collections>(json);

    [Fact]
    public void Commas()
    {
        for (int kept = 0; kept < 8; kept++)
        {
            Judge.Write(new Leading { A = (kept & 1) == 0 ? null : "a", B = (kept & 2) == 0 ? null : 0, C = kept, D = new Point { X = kept & 4 } });
            Judge.Write(new OnlyOptional { A = (kept & 1) == 0 ? null : "a", B = kept & 2, C = (kept & 4) == 0 ? null : "c" });
        }

        Judge.Everything(new Empty());
    }

    [Theory]
    [InlineData("""{"A":1}""")]
    [InlineData("""{"A":1,"B":2}""")]
    [InlineData("""{"B":{}}""")]
    public void Unknown(string json)
    {
        Judge.Read<Strict>(json);
        Judge.Read<Empty>(json);
    }

    [Fact]
    public void Inherited()
    {
        Judge.Everything(new Derived { Inherited = 1, Own = 2, Shared = "s" });
        Judge.Everything(new DerivedFromJson { Name = "n", Key = 1, More = 2 });
    }

    // A setter with code of its own is not called for a value that the document doesn't have.
    [Theory]
    [InlineData("""{"Number":1.5}""")]
    [InlineData("""{"Number":15e3}""")]
    [InlineData("""{"Number":1""")]
    [InlineData("""{"Number":1]""")]
    [InlineData("""{"Flag":truex}""")]
    [InlineData("""{"Flag":true "Number":1}""")]
    [InlineData("""{"Text":nullx}""")]
    public void ASetterSeesOnlyValuesOfTheDocument(string json)
    {
        Observed.Seen.Value = [];

        Assert.Throws<JsonException>(() => Observed.FromJson(json));
        Assert.Empty(Observed.Seen.Value);
        Assert.NotNull(Observed.FromJson("""{ "Number" : 1 , "Text" : null, "Flag":true }"""));
        Assert.Equal(["1", "", "True"], Observed.Seen.Value);
    }

    // A member keeps what the type gives it if the document does not have it, whether its setter is init-only or not.
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"Name":"a"}""")]
    [InlineData("""{"Name":null,"Count":0,"Items":null}""")]
    [InlineData("""{"Must":1}""")]
    [InlineData("""{"Must":1,"Name":"a","X":2}""")]
    public void Missing(string json)
    {
        Judge.Read<Defaults>(json);
        Judge.Read<Spot>(json);
        Judge.Read<DerivedInit>(json);
    }

    [Fact]
    public void Recursive() =>
        Judge.Everything(new Node { Value = 1, Next = new Node { Value = 2 }, Children = [new Node { Value = 3 }, new Node { Children = [] }] });

    [Theory]
    [InlineData("""{"A":1,"B":"x"}""")]
    [InlineData("""{"C":3}""")]
    [InlineData("""{}""")]
    public void PrivateConstructor(string json) => Judge.Read<Chooses>(json);

    [Fact]
    public void Names()
    {
        Judge.Everything(new Escaped { A = 1, @class = 2, Größe = 3 });
        string json = JsonSerializer.Serialize(new Camel { OrderId = 1, URLValue = 2, ID = 3, Renamed = 4 }, JsonSerializerOptions.Web);
        Assert.Equal(json, new Camel { OrderId = 1, URLValue = 2, ID = 3, Renamed = 4 }.ToJson());
        Assert.Equal(2, Camel.FromJson(json)!.URLValue);
    }
}
