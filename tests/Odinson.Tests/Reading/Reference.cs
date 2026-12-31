using System.Text.Json;

namespace Odinson.Tests.Reading;

internal delegate T Read<T>(ref JsonReader reader);

// Runs one input through Odinson and System.Text.Json and expects the same value, or an error from both.
internal static class Reference
{
    public static void AssertSame<T>(ReadOnlySpan<byte> json, Read<T> read)
    {
        (T? value, JsonException? error) = Run(json, read);
        (T? expected, Exception? expectedError) = Expected<T>(json);
        string shown = System.Text.Encoding.Latin1.GetString(json);
        Assert.True(error is null == expectedError is null, $"{shown}: {error?.Message ?? "no error"} but expected {expectedError?.Message ?? "no error"}");
        if (error is null)
            Assert.True(EqualityComparer<T>.Default.Equals(expected, value) && $"{expected}" == $"{value}", $"{shown}: {value} but expected {expected}");
    }

    // To the bit: a sign of zero and zeros at the end count too.
    public static void AssertSameDecimal(ReadOnlySpan<byte> json)
    {
        AssertSame(json, static (ref JsonReader reader) => reader.ReadDecimal());
        (decimal value, JsonException? error) = Run(json, static (ref JsonReader reader) => reader.ReadDecimal());
        if (error is null)
            Assert.Equal(decimal.GetBits(JsonSerializer.Deserialize<decimal>(json)), decimal.GetBits(value));
    }

    public static (T? Value, JsonException? Error) Run<T>(ReadOnlySpan<byte> json, Read<T> read)
    {
        try
        {
            var reader = new JsonReader(json);
            T value = read(ref reader);
            reader.End();
            return (value, null);
        }
        catch (JsonException error)
        {
            return (default, error);
        }
    }

    private static (T? Value, Exception? Error) Expected<T>(ReadOnlySpan<byte> json)
    {
        try
        {
            return (JsonSerializer.Deserialize<T>(json), null);
        }
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            return (default, error);
        }
    }
}
