using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Numbers in strings. System.Text.Json says what is right.
public sealed class NumberHandlingTests
{
    private static readonly string[] Members = ["I8", "I16", "I32", "I64", "U8", "U16", "U32", "U64", "F32", "F64", "D128"];

    public static TheoryData<string> Values =>
    [
        "1", "-1", "1.5", "null", "true", "[]", "\"1\"", "\"01\"", "\"+1\"", "\"-1\"", "\" 1\"", "\"1 \"", "\"1.0\"", "\"1.\"", "\".5\"", "\"1e2\"", "\"1E+2\"", "\"-0\"", "\"\"",
        "\"NaN\"", "\"nan\"", "\"Infinity\"", "\"-Infinity\"", "\"+Infinity\"", "\"infinity\"", "\"\u221E\"", "\"1,000\"", "\"\\u0031\"", "\"\\u004eaN\"", "\"1e400\"", "\"-1e400\"", "\"1e39\"", "\"0x1\"",
        "\"1.50\"", "\"79228162514264337593543950335\"", "\"79228162514264337593543950336\"", "\"1e-30\"", "\"1\\u0000\"", "\"1", "\"-128\"", "\"-129\"", "\"127\"", "\"128\"", "\"255\"", "\"256\"",
        "\"32768\"", "\"-32769\"", "\"65536\"", "\"2147483648\"", "\"-2147483649\"", "\"4294967296\"", "\"9223372036854775807\"", "\"9223372036854775808\"", "\"-9223372036854775808\"",
        "\"-9223372036854775809\"", "\"18446744073709551615\"", "\"18446744073709551616\"",
    ];

    [Theory]
    [MemberData(nameof(Values))]
    public void AValue(string json)
    {
        foreach (string member in Members)
        {
            string document = $$"""{"{{member}}":{{json}}}""";
            Judge.Read<FromStrings>(document);
            Judge.Read<AsStrings>(document);
            Judge.Read<NamedNumbers>(document);
            Judge.Read<AllForms>(document);
        }

        foreach (string member in new[] { "Optional", "Strict", "Kind", "Letter", "Own" })
            Judge.Read<Reach>($$"""{"{{member}}":{{json}}}""");
        foreach (string member in new[] { "List", "Set", "Array", "OptionalList" })
            Judge.Read<Reach>($$$"""{"{{{member}}}":[{{{json}}},2]}""");
        foreach (string member in new[] { "ByName", "ByNumber" })
            Judge.Read<Reach>($$$"""{"{{{member}}}":{"5":{{{json}}}}}""");
        Judge.Read<Reach>($$$"""{"Deep":[[{{{json}}}]]}""");
        Judge.Read<Reach>($$$"""{"Nested":{"X":{{{json}}}}}""");
    }

    [Fact]
    public void EveryFormIsWrittenAsInTheReference()
    {
        Judge.Write(new FromStrings { I32 = 1, F64 = 1.5, D128 = 2.50m });
        foreach (double value in new[] { 0, -0.0, 1.5, -2, 1e300, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Judge.Write(new AsStrings { I8 = -1, I16 = -2, I32 = -3, I64 = long.MinValue, U8 = 1, U16 = 2, U32 = 3, U64 = ulong.MaxValue, F32 = (float)value, F64 = value, D128 = 2.50m });
            Judge.Write(new NamedNumbers { I32 = 1, F32 = (float)value, F64 = value, D128 = 2.50m });
            Judge.Write(new AllForms { I32 = 1, F32 = (float)value, F64 = value, D128 = 2.50m });
        }

        Judge.Write(new Reach());
        Judge.Everything(Reach.Full);
    }

    [Fact]
    public void ABaseClassKeepsItsHandlingForItself() => Judge.Everything(new FromStringsToo { I = 1, J = 2 });
}

[Json]
[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed partial class FromStrings
{
    public sbyte I8 { get; set; }

    public short I16 { get; set; }

    public int I32 { get; set; }

    public long I64 { get; set; }

    public byte U8 { get; set; }

    public ushort U16 { get; set; }

    public uint U32 { get; set; }

    public ulong U64 { get; set; }

    public float F32 { get; set; }

    public double F64 { get; set; }

    public decimal D128 { get; set; }
}

[Json]
[JsonNumberHandling(JsonNumberHandling.WriteAsString)]
public sealed partial class AsStrings
{
    public sbyte I8 { get; set; }

    public short I16 { get; set; }

    public int I32 { get; set; }

    public long I64 { get; set; }

    public byte U8 { get; set; }

    public ushort U16 { get; set; }

    public uint U32 { get; set; }

    public ulong U64 { get; set; }

    public float F32 { get; set; }

    public double F64 { get; set; }

    public decimal D128 { get; set; }
}

[Json]
[JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
public sealed partial class NamedNumbers
{
    public sbyte I8 { get; set; }

    public short I16 { get; set; }

    public int I32 { get; set; }

    public long I64 { get; set; }

    public byte U8 { get; set; }

    public ushort U16 { get; set; }

    public uint U32 { get; set; }

    public ulong U64 { get; set; }

    public float F32 { get; set; }

    public double F64 { get; set; }

    public decimal D128 { get; set; }
}

[Json]
[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowNamedFloatingPointLiterals)]
public sealed partial class AllForms
{
    public sbyte I8 { get; set; }

    public short I16 { get; set; }

    public int I32 { get; set; }

    public long I64 { get; set; }

    public byte U8 { get; set; }

    public ushort U16 { get; set; }

    public uint U32 { get; set; }

    public ulong U64 { get; set; }

    public float F32 { get; set; }

    public double F64 { get; set; }

    public decimal D128 { get; set; }
}

[Json]
[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
public sealed partial class Reach
{
    public int? Optional { get; set; }

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    public int Strict { get; set; }

    public DayOfWeek Kind { get; set; }

    public char Letter { get; set; } = '1';

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? Own { get; set; }

    public List<long>? List { get; set; }

    public HashSet<int>? Set { get; set; }

    public byte[][]? Bytes { get; set; }

    public int[]? Array { get; set; }

    public List<int?>? OptionalList { get; set; }

    public Dictionary<string, decimal>? ByName { get; set; }

    public Dictionary<int, float>? ByNumber { get; set; }

    public int[][]? Deep { get; set; }

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    public List<int>? StrictList { get; set; }

    public Point? Nested { get; set; }

    public static Reach Full => new()
    {
        Optional = 1, Strict = 2, Kind = DayOfWeek.Friday, Own = 1.5, List = [1], Set = [2], Bytes = [[1]], Array = [3], OptionalList = [4, null],
        ByName = new() { ["5"] = 2.50m }, ByNumber = new() { [5] = 1.5f }, Deep = [[1]], StrictList = [6], Nested = new Point { X = 3 },
    };
}

[JsonNumberHandling(JsonNumberHandling.WriteAsString)]
public class InStrings
{
    public int I { get; set; }
}

[Json]
public sealed partial class FromStringsToo : InStrings
{
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public int J { get; set; }
}
