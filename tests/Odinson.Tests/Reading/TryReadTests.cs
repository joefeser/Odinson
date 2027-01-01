using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Odinson.Documents;
using Odinson.Tests.Generation;

namespace Odinson.Tests.Reading;

// TryFromJson against FromJson: the same documents, the same values, and the same places of errors.
public partial class TryReadTests
{
    [Theory]
    [InlineData("""{"Number":1""", JsonError.UnexpectedEnd, 11)]
    [InlineData("", JsonError.UnexpectedEnd, 0)]
    [InlineData("""{"Number" 1}""", JsonError.UnexpectedByte, 10)]
    [InlineData("""{"Number":1.5}""", JsonError.UnexpectedByte, 11)]
    [InlineData("""{"Number":1} x""", JsonError.DataAfterValue, 13)]
    [InlineData("{\"Text\":\"a\u0001\"}", JsonError.ControlCharacterInString, 10)]
    [InlineData("""{"Text":"ab\x"}""", JsonError.InvalidEscape, 11)]
    [InlineData("""{"Text":"ab\ud800"}""", JsonError.InvalidText, 8)]
    [InlineData("""{"Number":true}""", JsonError.InvalidNumber, 10)]
    [InlineData("""{"Number":3000000000}""", JsonError.NumberOutOfRange, 10)]
    [InlineData("""{"Day":"today"}""", JsonError.InvalidValue, 7)]
    [InlineData("""{"Strict":{"B":1}}""", JsonError.UnknownMember, 15)]
    [InlineData("""{"Required":{} }""", JsonError.MissingMember, 14)]
    [InlineData("""{"Animal":{"$type":"bird"}}""", JsonError.InvalidDerivedType, 10)]
    [InlineData("""{"Animal":{}}""", JsonError.InvalidDerivedType, 10)]
    [InlineData("""{"Animal":{"$type":"dog","$type":"dog"}}""", JsonError.InvalidDerivedType, 33)]
    [InlineData("""{"Price":"a b"}""", JsonError.ConverterFailed, 9)]
    [InlineData("""{"Careless":[1]}""", JsonError.ConverterFailed, 12)]
    [InlineData("""{"Copied":[1,2]}""", JsonError.ConverterFailed, 15)]
    [InlineData("""{"Price":"1""", JsonError.UnexpectedEnd, 11)]
    public void AnErrorHasItsKindAndPlace(string json, JsonError expected, int expectedPosition)
    {
        Assert.False(Everything.TryFromJson(Encoding.UTF8.GetBytes(json), out Everything? value, out JsonError error, out int position));
        Assert.Equal((null, expected, expectedPosition), (value, error, position));
        Assert.False(Everything.TryFromJson(Encoding.UTF8.GetBytes(json), out value));
        Assert.Null(value);
    }

    [Fact]
    public void TooDeepIsAnError()
    {
        string json = "{\"Other\":" + new string('[', 64) + new string(']', 64) + "}";

        Assert.False(Everything.TryFromJson(Encoding.UTF8.GetBytes(json), out _, out JsonError error, out int position));
        Assert.Equal((JsonError.TooDeep, 72), (error, position));
    }

    // Programs compare and store them.
    [Fact]
    public void TheNumbersOfTheErrorsStay() => Assert.Equal(
        [
            "None", "UnexpectedEnd", "UnexpectedByte", "DataAfterValue", "TooDeep", "ControlCharacterInString", "InvalidEscape", "InvalidText",
            "InvalidNumber", "NumberOutOfRange", "InvalidValue", "UnknownMember", "MissingMember", "InvalidDerivedType", "ConverterFailed",
        ],
        Enumerable.Range(0, Enum.GetValues<JsonError>().Length).Select(static number => ((JsonError)number).ToString()));

    [Fact]
    public void AValueIsReadWithoutAnError()
    {
        Assert.True(Line.TryFromJson("""{"Sku":"a","Quantity":2}"""u8, out Line? line, out JsonError error, out int position));
        Assert.Equal((new Line("a", 2), JsonError.None, 0), (line, error, position));
        Assert.True(Point.TryFromJson("""{"X":1,"Y":2}"""u8.ToArray(), out Point point));
        Assert.Equal((1, 2), (point.X, point.Y));
    }

    [Fact]
    public void NullIsAClassAndNoStruct()
    {
        Assert.True(Line.TryFromJson("null"u8, out Line? line, out JsonError error, out int position));
        Assert.Equal((null, JsonError.None, 0), (line, error, position));
        Assert.False(Point.TryFromJson("null"u8, out Point point, out error, out position));
        Assert.Equal((0, JsonError.UnexpectedByte, 0), (point.X, error, position));
    }

    // Nothing of a value that was only read in part.
    [Fact]
    public void AfterAnErrorTheValueIsTheDefault()
    {
        Assert.False(Point.TryFromJson("""{"X":1,"Y":2"""u8, out Point point));
        Assert.Equal((0, 0), (point.X, point.Y));
    }

    // Characters of one, two, three and four bytes before the error. The last one takes two places in a string.
    [Theory]
    [InlineData("{\"Text\":\"aé€😀\",\"Number\":x}", JsonError.InvalidNumber, 25)]
    [InlineData("{\"Text\":\"😀😀\\x\"}", JsonError.InvalidEscape, 13)]
    [InlineData("{\"é€😀\":1} x", JsonError.DataAfterValue, 11)]
    [InlineData("", JsonError.UnexpectedEnd, 0)]
    public void AnErrorInTextIsAtItsCharacter(string json, JsonError expected, int expectedPosition)
    {
        Assert.False(Everything.TryFromJson(json, out Everything? value, out JsonError error, out int position));
        Assert.Equal((null, expected, expectedPosition), (value, error, position));
        Assert.False(Everything.TryFromJson(json, out value));
        Assert.Null(value);
        Assert.ThrowsAny<JsonException>(() => Everything.FromJson(json));
    }

    // Not as data of a theory: an attribute can't hold such text.
    [Fact]
    public void HalfOfASurrogatePairInTextIsAnErrorWhereverItStands()
    {
        foreach ((string json, int expected) in ((string, int)[])[("{\"Text\":\"é\uD800\"}", 10), ("{\"Text\":\"é\uDE00\uD83D\"}", 10), ("{\"Number\":1}\uD83D", 12), ("\uDE00", 0)])
        {
            Assert.False(Everything.TryFromJson(json, out Everything? value, out JsonError error, out int position));
            Assert.Equal((null, JsonError.InvalidText, expected), (value, error, position));
            Assert.ThrowsAny<JsonException>(() => Everything.FromJson(json));
        }
    }

    [Fact]
    public void TextIsReadWithoutAnError()
    {
        Assert.True(Line.TryFromJson("""{"Sku":"é😀","Quantity":2}""", out Line? line, out JsonError error, out int position));
        Assert.Equal((new Line("é😀", 2), JsonError.None, 0), (line, error, position));
        Assert.True(Line.TryFromJson("null", out line));
        Assert.Null(line);
    }

    [Fact]
    public void NoTextIsAFaultOfTheProgram() => Assert.Throws<ArgumentNullException>("json", static () => Line.TryFromJson((string)null!, out _));

    // It is a fault of the program, not of the document.
    [Fact]
    public void AnotherExceptionOfAConverterPasses() =>
        Assert.Throws<FormatException>(static () => Everything.TryFromJson("""{"Broken":1}"""u8, out _));

    [Fact]
    public void TheSuiteGivesTheSame()
    {
        foreach (string path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "JsonTestSuite"), "*.json"))
        {
            byte[] json = File.ReadAllBytes(path);
            AssertSame<JsonAny>(json);
            AssertSame<Everything>(json);
            AssertSame<Empty>(json);
        }
    }

    [Fact]
    public void ARandomDocumentGivesTheSame()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            var random = new RandomDocument(seed);
            byte[] json = random.Write();
            for (int i = 0; i < 10; i++)
            {
                AssertSame<JsonAny>(json);
                AssertSame<Empty>(json);
                AssertSame<Everything>([.. "{\"Other\":"u8, .. json, (byte)'}']);
                json = random.Damage(json);
            }
        }
    }

    // Cut off anywhere, and with up to five wrong bytes.
    [Fact]
    public void ADamagedDocumentOfEveryKindOfTypeGivesTheSame()
    {
        AssertSameWhenDamaged<Everything>("""{"Number":1,"Text":"a\u00e9€","Day":"2026-01-02","Strict":{"A":1},"Required":{"Must":2},"Animal":{"$type":"dog"},"Price":"1.5 EUR","Other":[{},null]}""");
        AssertSameWhenDamaged<Scalars>("""{"Boolean":true,"SByte":-1,"Int16":2,"Int32":-3,"Int64":4,"Byte":5,"UInt16":6,"UInt32":7,"UInt64":8,"Single":1.5,"Double":-2.5e3,"Decimal":3.50,"Text":"\n","Letter":"b","Color":40,"Small":255}""");
        AssertSameWhenDamaged<Texts>("""{"Id":"6f9619ff-8b86-d011-b42d-00cf4fc964ff","At":"2026-01-02T03:04:05Z","AtOffset":"2026-01-02T03:04:05.123+10:00","Day":"2026-01-02","Time":"03:04:05","Span":"1.02:03:04","Bytes":"AQID","Link":"https://example.com/a","Version":"1.2.3"}""");
        AssertSameWhenDamaged<Nullables>("""{"Number":null,"Flag":true,"Color":2,"Id":null,"Point":{"X":1,"Y":2},"Price":1}""");
        AssertSameWhenDamaged<Collections>("""{"Numbers":[1,2,3],"Names":["a",null],"Points":[{"X":1}],"Doubles":[1.5],"Maybe":[1,null],"Set":["a","b"],"Jagged":[[1],[]],"Counts":{"a":1},"ByNumber":{"-1":"b"},"ByUnsigned":{"2":3},"Lines":{"c":[{"Sku":"d","Quantity":1}]}}""");
        AssertSameWhenDamaged<Order>("""{"Id":"a","Lines":[{"Sku":"b","Quantity":1,"Price":2.5,"Note":null,"Color":1}],"Customer":{"full-name":"Ada","Key":3},"Number":4}""");
        AssertSameWhenDamaged<Node>("""{"Value":1,"Next":{"Value":2},"Children":[{"Value":3,"Children":[]},null]}""");
        AssertSameWhenDamaged<Spot>("""{"X":1,"Name":"a"}""");
        AssertSameWhenDamaged<AbstractAnimal>("""{"$type":"dog","Age":3}""");
        AssertSameWhenDamaged<Weather>("""{"City":"Oslo","Temperature":-3.5,"Yesterday":null}""");
        AssertSameWhenDamaged<JsonAny>("""{"a":[1,"b",{"c":null}],"d":true}""");
    }

    private static void AssertSameWhenDamaged<T>(string text)
        where T : IJson<T>
    {
        byte[] json = Encoding.UTF8.GetBytes(text);
        Assert.True(JsonExtensions.TryFromJson<T>(json, out _, out JsonError error, out int position), $"{typeof(T)}: {error} at {position}");
        for (int length = 0; length <= json.Length; length++)
            AssertSame<T>(json.AsSpan(0, length));
        for (int seed = 0; seed < 400; seed++)
        {
            var random = new RandomDocument(seed);
            byte[] damaged = json;
            for (int i = 0; i < 5; i++)
            {
                damaged = random.Damage(damaged);
                AssertSame<T>(damaged);
            }
        }
    }

    private static void AssertSame<T>(ReadOnlySpan<byte> json)
        where T : IJson<T>
    {
        string shown = $"{typeof(T).Name} from {Encoding.Latin1.GetString(json)}";
        T? expected = default;
        JsonException? exception = null;
        try
        {
            expected = JsonSource.Read<T>(json);
        }
        catch (JsonException caught)
        {
            exception = caught;
        }

        bool isRead = JsonExtensions.TryFromJson(json, out T? value, out JsonError error, out int position);

        Assert.True(isRead == exception is null, $"{shown}: {error} but {exception?.Message ?? "no exception"}");
        Assert.Equal((shown, isRead), (shown, error == JsonError.None));
        AssertSameText(json, value, error, position);
        if (exception is null)
        {
            Assert.Equal((shown, Text(expected), 0), (shown, Text(value), position));
            return;
        }

        ReadOnlySpan<byte> before = json[..position];
        Assert.Equal((shown, exception.LineNumber, exception.BytePositionInLine), (shown, before.Count((byte)'\n'), position - before.LastIndexOf((byte)'\n') - 1));
        Assert.True(EqualityComparer<T>.Default.Equals(default, value), shown);
    }

    // The same document as text, if it is UTF-8.
    private static void AssertSameText<T>(ReadOnlySpan<byte> json, T? expected, JsonError expectedError, int expectedPosition)
        where T : IJson<T>
    {
        if (!System.Text.Unicode.Utf8.IsValid(json))
            return;
        string text = Encoding.UTF8.GetString(json);
        bool isRead = JsonExtensions.TryFromJson(text, out T? value, out JsonError error, out int position);
        Assert.Equal((text, expectedError == JsonError.None, expectedError), (text, isRead, error));
        Assert.Equal((text, Encoding.UTF8.GetCharCount(json[..expectedPosition]), isRead ? Text(expected) : null), (text, position, isRead ? Text(value) : null));
        Assert.Equal((text, isRead), (text, Record.Exception(() => JsonSource.Read<T>(text)) is null));
    }

    // Of a JsonAny that holds invalid text, what the exception says.
    private static string? Text<T>(T? value)
        where T : IJson<T>
    {
        try
        {
            return value is null ? null : JsonTarget.ToText(value);
        }
        catch (JsonException exception)
        {
            return exception.Message;
        }
    }

    [Json]
    public partial class Everything
    {
        public int Number { get; set; }
        public string? Text { get; set; }
        public DateOnly Day { get; set; }
        public Strict? Strict { get; set; }
        public DerivedInit? Required { get; set; }
        public AbstractAnimal? Animal { get; set; }
        public Money Price { get; set; }

        [JsonConverter(typeof(CarelessConverter))]
        public int Careless { get; set; }

        [JsonConverter(typeof(CopyingConverter))]
        public string? Copied { get; set; }

        [JsonConverter(typeof(BrokenConverter))]
        public int Broken { get; set; }
    }

    // Reads the start of an array and not its end.
    public static class CarelessConverter
    {
        public static int Read(ref JsonReader reader) => reader.EnterArray() ? reader.GetInt32() : 0;

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }

    // Its error comes from another reader, over a copy of the value.
    public static class CopyingConverter
    {
        public static string? Read(ref JsonReader reader) => reader.GetValue<JsonAny>().GetString();

        public static void Write(ref JsonWriter writer, string? value) => writer.WriteString(value);
    }

    public static class BrokenConverter
    {
        public static int Read(ref JsonReader reader) => throw new FormatException();

        public static void Write(ref JsonWriter writer, int value) => writer.WriteNumber(value);
    }
}
