using System.Text;
using System.Text.Json;
using Odinson.Documents;

namespace Odinson.Tests.Generation;

// Reads and writes with a generated type and with System.Text.Json, which says what is right.
internal static class Judge
{
    // What is read is compared as the JSON that System.Text.Json writes of it.
    public static void Read<T>(string json)
        where T : IJson<T> => Read<T>(Encoding.UTF8.GetBytes(json));

    public static void Read<T>(byte[] json)
        where T : IJson<T>
    {
        string expected = Try(() => JsonSerializer.Serialize(JsonSerializer.Deserialize<T>(json)));
        string actual = Try(() => JsonSerializer.Serialize(JsonSource.Read<T>(json.AsSpan())));
        Assert.True(expected == actual, $"{Encoding.Latin1.GetString(json)}\nexpected {expected}\nactual   {actual}");
    }

    public static void Write<T>(T value, JsonSerializerOptions? options = null)
        where T : IJson<T>
    {
        string expected = JsonSerializer.Serialize(value, options);
        Assert.Equal(expected, JsonTarget.ToText(value));

        // A buffer of every length: only the full one is enough, and nothing is written past its end.
        byte[] whole = Encoding.UTF8.GetBytes(expected);
        for (int length = 0; length <= whole.Length; length++)
        {
            byte[] buffer = new byte[length + 1];
            buffer[length] = 0xAA;
            bool fits = JsonTarget.TryWrite(value, buffer.AsSpan(0, length), out int written);
            Assert.Equal(length == whole.Length, fits);
            Assert.Equal(fits ? length : 0, written);
            Assert.Equal(0xAA, buffer[length]);
        }

        // Sent in parts of every small size.
        foreach (int size in (int[])[1, 2, 3, 5, 9, 20, 50, 200, 1000])
        {
            var stream = new MemoryStream();
            using var output = new StreamOutput(stream, size);
            JsonTarget.Write(value, output);
            output.SendRest();
            Assert.Equal(JsonTarget.ToBytes(value), stream.ToArray());
        }
    }

    // Both ways, then cut off at every length and with every byte damaged.
    public static void Everything<T>(T value)
        where T : IJson<T>
    {
        Write(value);
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(value);
        Read<T>(json);
        for (int length = 0; length < json.Length; length++)
            Read<T>(json[..length]);
        foreach (byte damage in "\"0x,}\\"u8)
        {
            for (int i = 0; i < json.Length; i++)
            {
                byte[] damaged = [.. json];
                damaged[i] = damage;
                Read<T>(damaged);
            }
        }
    }

    private static string Try(Func<string> run)
    {
        try
        {
            return run();
        }
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            return "an error";
        }
    }
}
