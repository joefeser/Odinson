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
