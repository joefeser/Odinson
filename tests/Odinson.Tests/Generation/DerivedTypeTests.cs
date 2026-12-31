using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Odinson.Documents;

namespace Odinson.Tests.Generation;

// Values of derived types. System.Text.Json says what is right, with the option that lets the type's name stand anywhere.
public sealed class DerivedTypeTests
{
    private static readonly JsonSerializerOptions Anywhere = new() { AllowOutOfOrderMetadataProperties = true };

    public static TheoryData<string> Documents =>
    [
        """{"$type":"dog","Name":"a","Bark":1}""", """{"Name":"a","$type":"dog","Bark":1}""", """{"Name":"a","Bark":{"$type":"cat"},"$type":"dog"}""", """{"Bark":1,"Name":"a" , "$type" : "dog" }""",
        """{"Name":"a"}""", """{"$type":"cat","Lives":9}""", """{"$type":"none"}""", """{"$type":7,"X":1}""", """{"X":1,"$type":7}""", """{"$type":"7"}""", """{"$type":7.0}""", """{"$type":8}""", """{"$type":-5}""",
        """{"$type":null}""", """{"$type":true}""", """{"$type":{}}""", """{"$type":["dog"]}""", """{"$type":"Dog"}""", """{"$type":"dog"}""", """{"$type":""}""", """{"$type":"\"dog\""}""",
        """{"\u0024type":"dog"}""", """{"$type":"d\u006fg","Bark":2}""", """{"$type":"\ud800"}""", """{"$type":"dog\ud800"}""", """{"$type":"\q"}""", """{"$type":"dog","$type":"cat"}""", """{"$type":"dog","$type":"dog"}""",
        """{"Name":"a","$type":"dog","Bark":1,"$type":"dog"}""", """{"$type":"puppy","Age":1,"Bark":2,"Name":"p"}""", """{"$type":"dog","Name":1}""", """{"$type":"dog","Bark":1""", """{"$type":"dog" "Bark":1}""", """{"$type" "dog"}""",
        """{"$type":}""", """{"$type":"do""", """{"Name":"a",}""", """{"Name":"a","$type":"dog"}x""", "{}", "null", "[]", "1", "", """{"":1}""", """{"q":[{"$type":"dog"}],"$type":"cat"}""", """{"kind":"dog"}""", """{"$type":"<\u00e9\u0022"}""",
    ];

    [Theory]
    [MemberData(nameof(Documents))]
    public void AreReadAsWhatTheyAre(string json)
    {
        Read<Animal>(json);
        Read<Dog>(json);
        Read<Puppy>(json);
        Read<AbstractAnimal>(json);
        Read<WritesNearest>(json);
        Read<WritesBase>(json);
        Read<ListsItself>(json);
        Read<BothList>(json);
        Read<MiddleLists>(json);
        Read<RejectsUnknown>(json);
        Read<RejectsUnknownToo>(json);
        Read<OwnKindName>(json.Replace("$type", "k\u00E9<", StringComparison.Ordinal).Replace("\\u0024type", "\\u006b\u00E9<", StringComparison.Ordinal));
        Read<Event>(json);
    }

    // For System.Text.Json a name is an error, whatever the setting, if it is no text. Odinson ignores that one too.
    [Theory]
    [MemberData(nameof(Documents))]
    public void UnknownNamesMayBeIgnored(string json)
    {
        if (json.Contains("ud800", StringComparison.Ordinal))
            return;
        if (json.Contains("$type\":\"", StringComparison.Ordinal) || !json.Contains("$type\":", StringComparison.Ordinal))
        {
            Read<IgnoresNames>(json);
            Read<IgnoresNamesAbstract>(json);
        }
    }

    // The methods that a listed type hides are internal, so those of another project's type are only hidden if it shows them.
    [Theory]
    [InlineData("")]
    [InlineData("[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Sample\")] ")]
    public void ABaseTypeOfAnotherProjectGivesNoWarning(string attribute)
    {
        const string Library = "[Json, JsonDerivedType(typeof(Dog), \"dog\")] public partial class Animal { public int Age { get; set; } } [Json] public partial class Dog : Animal;";
        Compiled compiled = Compiled.Against(attribute + Library,
            "[Json, JsonDerivedType(typeof(Tabby), \"tabby\")] public partial class Cat : Animal { public int Lives { get; set; } } [Json] public partial class Tabby : Cat; [Json] public partial class Cow : Animal;");
        Assert.Empty(compiled.Diagnostics);
        Assert.Empty(compiled.Problems);
    }

    [Fact]
    public void AreWrittenWithTheirName()
    {
        foreach (Animal? animal in new Animal?[] { new Dog { Name = "a", Bark = 1 }, new Animal { Name = "b" }, new Puppy { Age = 2 }, new Cat(), new Fish(), new Numbered { X = 1 }, new Nameless { Q = 3 }, new Below() })
            Write(animal!);
        Write(new Dog { Bark = 3 });
        Write(new Puppy { Age = 3 });
        Write<AbstractAnimal>(new AbstractDog());
        Write<AbstractAnimal>(new Unlisted());
        Write<ListsItself>(new ListsItself());
        Write<BothList>(new MiddleLists());
        Write<BothList>(new LastOfBoth());
        Write(new MiddleLists());
        Write<MiddleLists>(new LastOfBoth());
        Write<OwnKindName>(new OwnKindNameA { Z = 1 });
        Write<Event>(new Created(1, 2));
        Write<Event>(new Event(1));
        Write<RejectsUnknown>(new RejectsUnknownToo());
    }

    [Fact]
    public void UnlistedOnesAreWrittenAsTheSettingSays()
    {
        foreach (WritesNearest value in new WritesNearest[] { new(), new NearestA { A = 1 }, new NearestB { B = 1 }, new NearestC { C = 1 }, new NearestD { D = 1 }, new NearestE { E = 1 } })
            Write(value);
        Write<WritesBase>(new WritesBaseA());
        Write<WritesBase>(new WritesBaseB());
        Write<WritesBase>(new WritesBase());
        Write<WritesBaseAbstract>(new WritesBaseAbstractA());
        Write<WritesBaseAbstract>(new WritesBaseAbstractB { P = 1 });
        Write<ListsItselfNearest>(new ListsItselfNearestA());
        Write<ListsItselfBase>(new ListsItselfBaseA());
    }

    // The comma after the name depends on which members are absent.
    [Fact]
    public void AbsentMembersLeaveNoComma()
    {
        for (int bits = 0; bits < 8; bits++)
        {
            var value = new MayBeEmptyA { A = bits & 1, B = (bits & 2) == 0 ? null : "b", C = bits & 4 };
            Write<MayBeEmpty>(value);
            Write(value);
            Write<MayBeEmpty>(new HasOne { A = bits & 1 });
            Write<MayBeEmpty>(new EndsCertain { A = bits & 1, D = bits });
        }

        Write<MayBeEmpty>(new MayBeEmpty());
    }

    [Fact]
    public void WorkInsideOtherValues()
    {
        var zoo = new Zoo { First = new Dog(), All = [new Cat(), null, new Puppy { Age = 1 }], ByName = new() { ["x"] = new Dog { Name = "x" } }, Plain = new Dog() };
        Write(zoo);
        Read<Zoo>(JsonSerializer.Serialize(zoo));
        Read<Zoo>("""{"All":[{"Lives":1,"$type":"cat"},{"$type":"dog","Bark":1}],"First":{"Name":"q","$type":"puppy"}}""");
        Assert.IsType<Puppy>(Animal.FromJsonArray("""[{"Age":4,"$type":"puppy"}]"""u8)![0]);
        Assert.IsType<Dog>(JsonAny.FromJson("""{"$type":"dog"}""").GetValue<Animal>());
    }

    [Fact]
    public void EveryCutAndDamageIsJudgedAlike()
    {
        foreach (string json in new[] { """{"$type":"dog","Bark":1,"Name":"a"}""", """{"Bark":1,"Name":"a","$type":"dog"}""" })
        {
            for (int length = 0; length < json.Length; length++)
            {
                Read<Animal>(json[..length]);
                foreach (char damage in "\"0x,}\\")
                {
                    string damaged = $"{json[..length]}{damage}{json[(length + 1)..]}";
                    if (damaged.Contains("$type", StringComparison.Ordinal) || !damaged.Contains('$', StringComparison.Ordinal))
                        Read<Animal>(damaged);
                }
            }
        }
    }

    // As with every type, the members that nobody knows are kept, but not the name of the type if the base type asked for it.
    [Fact]
    public void TheNameIsNoUnknownMember()
    {
        KeeperBase? kept = KeeperBase.FromJson("""{"x":1,"$type":"keeper"}""");
        Assert.Equal(["x"], Assert.IsType<Keeper>(kept).Extra!.Keys);
        Assert.Equal("""{"$type":"keeper","Name":null,"x":1}""", kept!.ToJson());
        Assert.Equal("""{"Name":null,"x":1}""", ((Keeper)kept).ToJson());
        Assert.Equal(["$type"], Keeper.FromJson("""{"$type":"keeper"}""")!.Extra!.Keys);
    }

    // For System.Text.Json every other name with a dollar sign is an error in such a type.
    [Fact]
    public void OtherNamesWithADollarSignAreOrdinaryOnes()
    {
        Assert.Equal("a", Assert.IsType<Dog>(Animal.FromJson("""{"$id":"1","Name":"a","$type":"dog"}""")).Name);
        Assert.IsType<Animal>(Animal.FromJson("""{"$Type":"dog"}"""));
    }

    [Fact]
    public void ErrorsSayWhatIsWrong()
    {
        Assert.Contains("\"bird\"", Assert.ThrowsAny<JsonException>(() => Animal.FromJson(""" {"$type":"bird"}""")).Message, StringComparison.Ordinal);
        JsonException missing = Assert.ThrowsAny<JsonException>(() => ZooOfAbstract.FromJson("""{"A":{"Name":"x"}}"""));
        Assert.Contains("abstract", missing.Message, StringComparison.Ordinal);
        Assert.Equal("$.A", missing.Path);
        Assert.Contains("too early", Assert.ThrowsAny<JsonException>(() => AbstractAnimal.FromJson("""{"Name":""")).Message, StringComparison.Ordinal);
        Assert.Contains("twice", Assert.ThrowsAny<JsonException>(() => Animal.FromJson("""{"$type":"dog","$type":"dog"}""")).Message, StringComparison.Ordinal);

        // An abstract type can only be written.
        Assert.ThrowsAny<JsonException>(() => WritesNearest.FromJson("""{"$type":"base"}"""));
        Assert.Contains("list of derived types", Assert.Throws<NotSupportedException>(((Animal)new Fish()).ToJson).Message, StringComparison.Ordinal);
    }

    private static void Read<T>(string json)
        where T : class, IJson<T>
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(json);
        string expected = Try(() => Describe(JsonSerializer.Deserialize<T>(utf8, Anywhere)));
        string actual = Try(() => Describe(JsonSource.Read<T>(utf8.AsSpan())));
        Assert.True(expected == actual, $"{typeof(T).Name} {json}\nexpected {expected}\nactual   {actual}");
    }

    private static void Write<T>(T value)
        where T : class, IJson<T>
    {
        string expected = Try(() => JsonSerializer.Serialize(value));
        Assert.Equal(expected, Try(() => JsonTarget.ToText(value)));
        if (expected != "an error")
            Judge.Write(value);
    }

    private static string Describe(object? value) => value is null ? "null" : $"{value.GetType().Name} {JsonSerializer.Serialize(value, value.GetType())}";

    private static string Try(Func<string> run)
    {
        try
        {
            return run();
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            return "an error";
        }
    }
}

[Json]
[JsonDerivedType(typeof(Dog), "dog")]
[JsonDerivedType(typeof(Cat), "cat")]
[JsonDerivedType(typeof(Puppy), "puppy")]
[JsonDerivedType(typeof(Numbered), 7)]
[JsonDerivedType(typeof(Below), -5)]
[JsonDerivedType(typeof(Nameless))]
public partial class Animal
{
    public string? Name { get; set; }
}

[Json]
public partial class Dog : Animal
{
    public int Bark { get; set; }
}

[Json]
public partial class Puppy : Dog
{
    public int Age { get; set; }
}

[Json]
public partial class Cat : Animal
{
    public int Lives { get; set; }
}

[Json]
public partial class Numbered : Animal
{
    public int X { get; set; }
}

[Json]
public partial class Below : Animal;

[Json]
public partial class Nameless : Animal
{
    public int Q { get; set; }
}

[Json]
public partial class Fish : Animal;

// Apart, as System.Text.Json doesn't know JsonAny.
[Json]
[JsonDerivedType(typeof(Keeper), "keeper")]
public partial class KeeperBase
{
    public string? Name { get; set; }
}

[Json]
public partial class Keeper : KeeperBase
{
    [JsonExtensionData]
    public Dictionary<string, JsonAny>? Extra { get; set; }
}

[Json]
public partial class Zoo
{
    public Animal? First { get; set; }

    public List<Animal?>? All { get; set; }

    public Dictionary<string, Animal>? ByName { get; set; }

    public Dog? Plain { get; set; }
}

[Json]
public partial class ZooOfAbstract
{
    public AbstractAnimal? A { get; set; }
}

[Json]
[JsonDerivedType(typeof(AbstractDog), "dog")]
public abstract partial class AbstractAnimal
{
    public string? Name { get; set; }
}

[Json]
public partial class AbstractDog : AbstractAnimal
{
    public int Bark { get; set; }
}

[Json]
public partial class Unlisted : AbstractAnimal;

[Json]
[JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToNearestAncestor)]
[JsonDerivedType(typeof(NearestA), "dog")]
[JsonDerivedType(typeof(NearestB), "cat")]
[JsonDerivedType(typeof(NearestD), "none")]
[JsonDerivedType(typeof(NearestBase), "base")]
public partial class WritesNearest
{
    public int P { get; set; }
}

[Json]
public partial class NearestA : WritesNearest
{
    public int A { get; set; }
}

[Json]
public partial class NearestB : NearestA
{
    public int B { get; set; }
}

public class NearestC : NearestB
{
    public int C { get; set; }
}

[Json]
[JsonDerivedType(typeof(NearestE), "e")]
public abstract partial class NearestBase : WritesNearest
{
    public int D { get; set; }
}

[Json]
public partial class NearestD : NearestBase;

[Json]
public partial class NearestE : NearestBase
{
    public int E { get; set; }
}

[Json]
[JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToBaseType)]
[JsonDerivedType(typeof(WritesBaseA), "dog")]
public partial class WritesBase
{
    public int P { get; set; }
}

[Json]
public partial class WritesBaseA : WritesBase
{
    public int A { get; set; }
}

public class WritesBaseB : WritesBaseA;

[Json]
[JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToBaseType)]
[JsonDerivedType(typeof(WritesBaseAbstractA), "dog")]
public abstract partial class WritesBaseAbstract
{
    public int P { get; set; }
}

[Json]
public partial class WritesBaseAbstractA : WritesBaseAbstract;

public class WritesBaseAbstractB : WritesBaseAbstract;

[Json]
[JsonDerivedType(typeof(ListsItself), "dog")]
public partial class ListsItself
{
    public int Bark { get; set; }
}

[Json]
[JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToNearestAncestor)]
[JsonDerivedType(typeof(ListsItselfNearest), "self")]
public partial class ListsItselfNearest;

public class ListsItselfNearestA : ListsItselfNearest;

[Json]
[JsonPolymorphic(UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToBaseType)]
[JsonDerivedType(typeof(ListsItselfBase), "self")]
public partial class ListsItselfBase;

public class ListsItselfBaseA : ListsItselfBase;

[Json]
[JsonDerivedType(typeof(MiddleLists), "dog")]
public partial class BothList;

[Json]
[JsonDerivedType(typeof(LastOfBoth), "cat")]
public partial class MiddleLists : BothList;

[Json]
public partial class LastOfBoth : MiddleLists;

[Json]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonDerivedType(typeof(RejectsUnknownToo), "dog")]
public partial class RejectsUnknown;

[Json]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public partial class RejectsUnknownToo : RejectsUnknown;

[Json]
[JsonPolymorphic(TypeDiscriminatorPropertyName = "k\u00E9<")]
[JsonDerivedType(typeof(OwnKindNameA), "<\u00E9\"")]
[JsonDerivedType(typeof(OwnKindNameB), "dog")]
[JsonDerivedType(typeof(OwnKindNameC), "")]
public partial class OwnKindName;

[Json]
public partial class OwnKindNameA : OwnKindName
{
    public int Z { get; set; }
}

[Json]
public partial class OwnKindNameB : OwnKindName;

[Json]
public partial class OwnKindNameC : OwnKindName;

[Json]
[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(IgnoresNamesA), "dog")]
public partial class IgnoresNames
{
    public string? Name { get; set; }
}

[Json]
public partial class IgnoresNamesA : IgnoresNames;

[Json]
[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(IgnoresNamesAbstractA), "dog")]
public abstract partial class IgnoresNamesAbstract;

[Json]
public partial class IgnoresNamesAbstractA : IgnoresNamesAbstract;

[Json]
[JsonDerivedType(typeof(Created), "dog")]
public partial record Event(int Id);

[Json]
public partial record Created(int Id, int By) : Event(Id);

[Json]
[JsonDerivedType(typeof(MayBeEmptyA), "a")]
[JsonDerivedType(typeof(HasOne), "one")]
[JsonDerivedType(typeof(EndsCertain), "end")]
public partial class MayBeEmpty;

[Json]
public partial class MayBeEmptyA : MayBeEmpty
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int A { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? B { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int C { get; set; }
}

[Json]
public partial class HasOne : MayBeEmpty
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int A { get; set; }
}

[Json]
public partial class EndsCertain : MayBeEmpty
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int A { get; set; }

    public int D { get; set; }
}
