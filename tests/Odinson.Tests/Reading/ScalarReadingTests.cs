using System.Text;

namespace Odinson.Tests.Reading;

public class ScalarReadingTests
{
    public static TheoryData<string> Numbers =>
    [
        "0", "-0", "1", "-1", "9", "10", "127", "128", "-128", "-129", "255", "256", "32767", "32768", "-32768", "-32769", "65535", "65536",
        "2147483647", "2147483648", "-2147483648", "-2147483649", "4294967295", "4294967296",
        "9223372036854775807", "9223372036854775808", "-9223372036854775808", "-9223372036854775809",
        "18446744073709551615", "18446744073709551616", "19999999999999999999", "20000000000000000000", "99999999999999999999",
        "100000000000000000000", "00", "01", "-01", "-", "--1", "+1", ".5", "1.", "1.0", "1.5", "-1.5", "1e2", "1E2", "1e+2", "1e-2", "1e", "1e+",
        "1.5e3", "1e999", "-1e999", "1e39", "1e-999", "4.9e-324", "1.7976931348623157e308", "0.1", "0.30000000000000004", "123456789.123456789",
        "79228162514264337593543950335", "79228162514264337593543950336", "1.00", "1e28", "1e29", "0.0000000000000000000000000001",
        "0.00000000000000000000000000001", "1.23456789012345678901234567890123", "1e-28", "1.10e1", "0e0", "0.0e5", "1 ", " 1", "\t\r\n1\n", "1x", "1 1", "\"1\"", "null", "true",
        "NaN", "Infinity", "", " ", "[1]", "1,", "0x1", "1_0", "1.5.5", "1e2e3", "1e2.5",
    ];

    [Theory]
    [MemberData(nameof(Numbers))]
    public void ANumberIsReadAsTheReferenceReadsIt(string text)
    {
        byte[] json = Encoding.UTF8.GetBytes(text);
        Reference.AssertSame(json, static (ref JsonReader reader) => (sbyte)reader.ReadSigned(sbyte.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => (short)reader.ReadSigned(short.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => (int)reader.ReadSigned(int.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => reader.ReadSigned(long.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => (byte)reader.ReadUnsigned(byte.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => (ushort)reader.ReadUnsigned(ushort.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => (uint)reader.ReadUnsigned(uint.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => reader.ReadUnsigned(ulong.MaxValue));
        Reference.AssertSame(json, static (ref JsonReader reader) => reader.ReadDouble());
        Reference.AssertSame(json, static (ref JsonReader reader) => reader.ReadSingle());
        Reference.AssertSameDecimal(json);
    }

    // The lengths around the longest that the short way takes, and points at every place.
    [Fact]
    public void ARandomNumberIsReadAsTheReferenceReadsIt()
    {
        var random = new Random(2);
        for (int i = 0; i < 20_000; i++)
        {
            string digits = string.Concat(Enumerable.Range(0, random.Next(1, 24)).Select(_ => (char)('0' + random.Next(10))));
            int point = random.Next(1, digits.Length + 1);
            string whole = digits[..point].TrimStart('0');
            string text = $"{(random.Next(2) == 0 ? "-" : "")}{(whole.Length == 0 ? "0" : whole)}{(point < digits.Length ? "." : "")}{digits[point..]}";
            byte[] json = Encoding.UTF8.GetBytes(text);
            Reference.AssertSameDecimal(json);
            Reference.AssertSame(json, static (ref JsonReader reader) => reader.ReadDouble());
        }
    }

    // One bit more than a double has: the short way would round the integer first and then the quotient.
    [Theory]
    [InlineData("9007199254740991")]
    [InlineData("9007199254740992")]
    [InlineData("9007199254740993")]
    [InlineData("9007199254740.993")]
    [InlineData("-0.9007199254740993")]
    [InlineData("0.00000000000000001")]
    [InlineData("-0.0")]
    [InlineData("0.00")]
    [InlineData("-0")]
    [InlineData("-0.000000000000000")]
    [InlineData("0.0000000000000000")]
    public void ANumberAtTheLimitIsReadAsTheReferenceReadsIt(string text)
    {
        byte[] json = Encoding.UTF8.GetBytes(text);
        Reference.AssertSame(json, static (ref JsonReader reader) => reader.ReadDouble());
        Reference.AssertSameDecimal(json);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("tru")]
    [InlineData("truex")]
    [InlineData("fals")]
    [InlineData("True")]
    [InlineData("null")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(" true ")]
    public void ABooleanIsReadAsTheReferenceReadsIt(string text) =>
        Reference.AssertSame(Encoding.UTF8.GetBytes(text), static (ref JsonReader reader) => reader.ReadBoolean());

    // Each piece stands at every offset up to two vectors' length, alone and with text behind it.
    [Theory]
    [InlineData("")]
    [InlineData("é")]
    [InlineData("€")]
    [InlineData("😀")]
    [InlineData("\\n")]
    [InlineData("\\\"\\\\\\/\\b\\f\\n\\r\\t")]
    [InlineData("\\u0041\\u00e9\\uD83D\\uDE00")]
    [InlineData("\\ud800")]
    [InlineData("\\ude00")]
    [InlineData("\\ud800\\u0041")]
    [InlineData("\\ud800x")]
    [InlineData("\\u12")]
    [InlineData("\\u12g4")]
    [InlineData("\\x")]
    [InlineData("\\")]
    [InlineData("\n")]
    [InlineData("\u001f")]
    [InlineData("\u007f")]
    [InlineData("\0")]
    [InlineData("\"")]
    public void AStringIsReadAsTheReferenceReadsIt(string piece)
    {
        for (int before = 0; before <= 20; before++)
        {
            for (int after = 0; after <= 10; after += 5)
            {
                string text = $"\"{new string('a', before)}{piece}{new string('z', after)}\"";
                Reference.AssertSame(Encoding.UTF8.GetBytes(text), ReadText);
            }
        }
    }

    [Fact]
    public void EveryPairOfBytesInAStringIsReadAsTheReferenceReadsIt()
    {
        for (int pair = 0; pair < 1 << 16; pair++)
            Reference.AssertSame([(byte)'"', (byte)pair, (byte)(pair >> 8), (byte)'"'], ReadText);
    }

    [Theory]
    [InlineData(255)]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(5000)]
    public void ALongStringIsReadAsTheReferenceReadsIt(int length)
    {
        Reference.AssertSame(Encoding.UTF8.GetBytes($"\"{new string('a', length)}\""), ReadText);
        Reference.AssertSame(Encoding.UTF8.GetBytes($"\"{new string('é', length)}\\n\""), ReadText);
    }

    // A name is compared as bytes, so invalid UTF-8 in it is only a name that nobody knows.
    [Theory]
    [InlineData("\"plain\" :", "plain")]
    [InlineData("\"\\u0061\\n\\uD83D\\uDE00é\":", "a\n😀é")]
    [InlineData("\"\":", "")]
    public void ANameIsReadAsBytesAndAsText(string text, string name)
    {
        var reader = new JsonReader(Encoding.UTF8.GetBytes(text));
        Assert.Equal(name, Encoding.UTF8.GetString(reader.ReadName()));
        reader.End();

        reader = new JsonReader(Encoding.UTF8.GetBytes(text));
        Assert.Equal(name, reader.ReadKey());
        reader.End();
    }

    [Theory]
    [InlineData("\"a\"")]
    [InlineData("a:")]
    [InlineData("\"\\ud800\":")]
    public void AWrongNameIsAnError(string text)
    {
        var reader = new JsonReader(Encoding.UTF8.GetBytes(text));
        reader.ReadName();
        Assert.True(reader.Failed);

        reader = new JsonReader(Encoding.UTF8.GetBytes(text));
        reader.ReadKey();
        Assert.True(reader.Failed);
    }

    private static string? ReadText(ref JsonReader reader) => reader.TryReadNull() ? null : reader.ReadString();
}
