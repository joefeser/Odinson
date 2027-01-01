using System.Buffers;
using System.Text;
using System.Text.Json;
using Odinson.Formats;
using Odinson.Tests.Reading;

namespace Odinson.Tests.Formats;

public class JsonFormatTests
{
    private delegate void Put<T>(ref JsonWriter writer, T value);

    private static readonly string[] Texts =
    [
        "", "a", "ab", "é", "\\n", "\\u0061", "\\ud800", "1", "01234567-89ab-cdef-0123-456789ABCDEF", "0123456789abcdef0123456789abcdef", "{01234567-89ab-cdef-0123-456789abcdef}",
        "2024-02-29", "2023-02-29", "0001-01-01", "0000-01-01", "9999-12-31", "2024-13-01", "2024-1-1", "2024-01-02T", "2024-01-02T03", "2024-01-02T03:04", "2024-01-02T03:04Z", "2024-01-02T03:04:05",
        "2024-01-02 03:04:05", "2024-01-02t03:04:05z", "2024-01-02T03:04:05.", "2024-01-02T03:04:05.1", "2024-01-02T03:04:05.1234567", "2024-01-02T03:04:05.12345678901234560", "2024-01-02T03:04:05.1234567890123456",
        "2024-01-02T03:04:05.1Z", "2024-01-02T03:04:05+01:00", "2024-01-02T03:04:05-14:00", "2024-01-02T03:04:05+14:01", "2024-01-02T03:04:05+15:00", "2024-01-02T03:04:05+01", "2024-01-02T03:04:05+1", "2024-01-02T03:04:05+0100",
        "2024-01-02T24:00:00", "2024-01-02T23:60:00", "2024-01-02T23:59:60", "2024-01-02T03:04:05Zx", "2024-01-02T03:04:05\\u002b01:00", "\\u0032024-01-02T03:04:05\\u002B01:00", "2024-01-02T03:04:05\\u002b01:00\\ud800", "\\u0032\\u0030\\u0032\\u0034\\u002d\\u0030\\u0031\\u002d\\u0030\\u0032\\u0054\\u0030\\u0033\\u003a\\u0030\\u0034\\u003a\\u0030\\u0035\\u002e\\u0031\\u0032\\u0033\\u0034\\u0035\\u0036\\u0037\\u0038\\u0039\\u0030\\u0031\\u0032\\u0033\\u0034\\u0035\\u0036\\u002b\\u0030\\u0031\\u003a\\u0030\\u0030", "\\u0032\\u0030\\u0032\\u0034\\u002d\\u0030\\u0031\\u002d\\u0030\\u0032\\u0054\\u0030\\u0033\\u003a\\u0030\\u0034\\u003a\\u0030\\u0035\\u002e\\u0031\\u0032\\u0033\\u0034\\u0035\\u0036\\u0037\\u0038\\u0039\\u0030\\u0031\\u0032\\u0033\\u0034\\u0035\\u0036\\u002b\\u0030\\u0031\\u003a\\u0030\\u0030\\u0030", "0001-01-01T00:00:00+01:00", "9999-12-31T23:59:59-01:00", "2024-01-02Z", "2024-01-02T03:04+01:00",
        "00:00:00", "23:59:59", "24:00:00", "1.02:03:04", "-1.02:03:04", "-00:00:01", "12:34", "12:34:56.7", "12:34:56.7890123", "12:34:56.78901234", "1", "1.2", " 12:34:56", "12:34:56 ", "+12:34:56", "10675199.02:48:05.4775807", "10675200.00:00:00", "::", "1:2:3",
        "AQI=", "AQID", "AQ==", "AQ", "A", "AQI", "A Q I D", "+/+/", "-_-_", "AQID====", "=", "https://example.org/a?b=c", "/relative", "http://", "1.2", "1.2.3", "1.2.3.4", "1.2.3.4.5", " 1.2", "1.2 ", "1.-2", "1.+2", "01.02",
    ];

    [Fact]
    public void ATextIsReadAsTheReferenceReadsIt()
    {
        foreach (string text in Texts)
            AssertRead($"\"{text}\"");
        foreach (string text in (string[])["1", "null", "true", "{}", "\"", "[]"])
            AssertRead(text, isString: false);
    }

    // Changes one or two characters of valid texts.
    [Fact]
    public void ADamagedTextIsReadAsTheReferenceReadsIt()
    {
        var random = new Random(7);
        for (int i = 0; i < 40_000; i++)
        {
            char[] text = Texts[random.Next(Texts.Length)].ToCharArray();
            for (int change = random.Next(1, 3); change > 0 && text.Length > 0; change--)
                text[random.Next(text.Length)] = "0123456789-:.TZ+ =a"[random.Next(19)];
            AssertRead($"\"{new string(text)}\"");
        }
    }

    [Fact]
    public void AValueIsWrittenAsTheReferenceWritesIt()
    {
        var random = new Random(3);
        for (int i = 0; i < 3000; i++)
        {
            // Every number of trailing zeros in the fraction.
            long unit = (long)Math.Pow(10, random.Next(9));
            long ticks = random.NextInt64(DateTime.MaxValue.Ticks) / unit * unit;
            var time = new DateTime(ticks);
            var offset = TimeSpan.FromMinutes(random.Next(-14 * 60, (14 * 60) + 1));
            AssertPut(time, JsonFormat.PutDateTime);
            AssertPut(DateTime.SpecifyKind(time, DateTimeKind.Utc), JsonFormat.PutDateTime);
            AssertPut(DateTime.SpecifyKind(time, DateTimeKind.Local), JsonFormat.PutDateTime);
            if (ticks - offset.Ticks is var utc && utc > 0 && utc < DateTime.MaxValue.Ticks)
                AssertPut(new DateTimeOffset(time, offset), JsonFormat.PutDateTimeOffset);
            AssertPut(DateOnly.FromDateTime(time), JsonFormat.PutDateOnly);
            AssertPut(TimeOnly.FromDateTime(time), JsonFormat.PutTimeOnly);
            AssertPut(new TimeSpan(random.NextInt64() / unit * unit * (random.Next(2) == 0 ? 1 : -1)), JsonFormat.PutTimeSpan);
            byte[] bytes = new byte[i < 1000 ? i : 16];
            random.NextBytes(bytes);
            AssertPut(bytes, static (ref JsonWriter writer, byte[] value) => JsonFormat.PutBytes(ref writer, value));
            AssertPut(new Guid(bytes.AsSpan().Length >= 16 ? bytes.AsSpan(0, 16) : new byte[16]), JsonFormat.PutGuid);
        }

        AssertPut(TimeSpan.MinValue, JsonFormat.PutTimeSpan);
        AssertPut(DateTime.MinValue, JsonFormat.PutDateTime);
        AssertPut(DateTime.MaxValue, JsonFormat.PutDateTime);
        for (DateOnly day = DateOnly.MinValue; day < DateOnly.MaxValue.AddDays(-7); day = day.AddDays(7))
            AssertPut(day, JsonFormat.PutDateOnly);
        for (int minutes = -14 * 60; minutes <= 14 * 60; minutes++)
            AssertPut(new DateTimeOffset(2024, 2, 29, 23, 59, 59, TimeSpan.FromMinutes(minutes)), JsonFormat.PutDateTimeOffset);
        for (int character = 0; character <= char.MaxValue; character++)
            AssertPut((char)character, JsonFormat.PutChar);
    }

    private static void AssertRead(string text, bool isString = true)
    {
        byte[] json = Encoding.UTF8.GetBytes(text);
        Reference.AssertSame(json, JsonFormat.ReadChar);
        Reference.AssertSame(json, JsonFormat.ReadGuid);
        if (Environment.Version.Major >= 11 && text.Contains("T24", StringComparison.OrdinalIgnoreCase))
        {
            // The end of a day, which System.Text.Json accepts since .NET 11.
            Assert.NotNull(Reference.Run(json, static (ref JsonReader reader) => JsonFormat.ReadDateTime(ref reader)).Error);
            Assert.NotNull(Reference.Run(json, static (ref JsonReader reader) => JsonFormat.ReadDateTimeOffset(ref reader)).Error);
        }
        else
        {
            Reference.AssertSame(json, static (ref JsonReader reader) => JsonFormat.ReadDateTime(ref reader));
            Reference.AssertSame(json, static (ref JsonReader reader) => JsonFormat.ReadDateTimeOffset(ref reader));
        }

        Reference.AssertSame(json, JsonFormat.ReadDateOnly);
        Reference.AssertSame(json, JsonFormat.ReadTimeOnly);
        Reference.AssertSame(json, JsonFormat.ReadTimeSpan);
        Reference.AssertSame(json, static (ref JsonReader reader) => reader.TryReadNull() ? null : JsonFormat.ReadUri(ref reader));
        if (Environment.Version.Major >= 11 && text.StartsWith("\"+"))
            Assert.NotNull(Reference.Run(json, static (ref JsonReader reader) => JsonFormat.ReadVersion(ref reader)).Error); // Accepted there since .NET 11.
        else
            Reference.AssertSame(json, static (ref JsonReader reader) => reader.TryReadNull() ? null : JsonFormat.ReadVersion(ref reader));
        if (!isString)
            return;

        (byte[]? value, JsonException? error) = Reference.Run(json, JsonFormat.ReadBytes);
        byte[]? expected = null;
        try
        {
            expected = JsonSerializer.Deserialize<byte[]>(json);
        }
        catch (JsonException)
        {
        }

        Assert.Equal((text, expected is null), (text, error is not null));
        Assert.Equal(expected, value);
    }

    private static void AssertPut<T>(T value, Put<T> put)
    {
        var output = new ArrayBufferWriter<byte>();
        var writer = new JsonWriter(output);
        put(ref writer, value);
        writer.End();
        Assert.Equal(JsonSerializer.Serialize(value), Encoding.UTF8.GetString(output.WrittenSpan));
    }
}
