using System.Buffers.Text;
using System.ComponentModel;

namespace Odinson.Formats;

/// <summary>For generated code: numbers that may stand in strings.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonNumber
{
    /// <summary>Reads an integer, or a string that holds one, from -maximum - 1 to maximum.</summary>
    public static long ReadSigned(ref JsonReader reader, long maximum)
    {
        if (!reader.IsAtString())
            return reader.ReadSigned(maximum);
        ReadOnlySpan<byte> text = reader.ReadText();
        if (Utf8Parser.TryParse(text, out long value, out int length) && length == text.Length && value <= maximum && value >= ~maximum)
            return value;
        reader.FailValue();
        return 0;
    }

    /// <summary>Reads an integer, or a string that holds one, from 0 to maximum.</summary>
    public static ulong ReadUnsigned(ref JsonReader reader, ulong maximum)
    {
        if (!reader.IsAtString())
            return reader.ReadUnsigned(maximum);
        ReadOnlySpan<byte> text = reader.ReadText();
        if (Utf8Parser.TryParse(text, out ulong value, out int length) && length == text.Length && value <= maximum)
            return value;
        reader.FailValue();
        return 0;
    }

    /// <summary>Reads a number, or a string that holds one.</summary>
    public static decimal ReadDecimal(ref JsonReader reader)
    {
        if (!reader.IsAtString())
            return reader.ReadDecimal();
        ReadOnlySpan<byte> text = reader.ReadText();
        if (Utf8Parser.TryParse(text, out decimal value, out int length) && length == text.Length)
            return value;
        reader.FailValue();
        return 0;
    }

    /// <summary>Reads a number, or a string that holds NaN, Infinity or -Infinity, or any number.</summary>
    public static double ReadDouble(ref JsonReader reader, bool anyNumber)
    {
        if (!reader.IsAtString())
            return reader.ReadDouble();
        ReadOnlySpan<byte> text = reader.ReadText();
        if (TryReadName(text, out double name))
            return name;
        if (anyNumber && Utf8Parser.TryParse(text, out double value, out int length) && length == text.Length && double.IsFinite(value))
            return value;
        reader.FailValue();
        return 0;
    }

    /// <summary>Reads a number, or a string that holds NaN, Infinity or -Infinity, or any number.</summary>
    public static float ReadSingle(ref JsonReader reader, bool anyNumber)
    {
        if (!reader.IsAtString())
            return reader.ReadSingle();
        ReadOnlySpan<byte> text = reader.ReadText();
        if (TryReadName(text, out double name))
            return (float)name;
        if (anyNumber && Utf8Parser.TryParse(text, out float value, out int length) && length == text.Length && float.IsFinite(value))
            return value;
        reader.FailValue();
        return 0;
    }

    /// <summary>Writes the number in a string.</summary>
    public static void PutSigned(ref JsonWriter writer, long value)
    {
        writer.PutRaw("\""u8);
        writer.PutSigned(value);
        writer.PutRaw("\""u8);
    }

    /// <summary>Writes the number in a string.</summary>
    public static void PutUnsigned(ref JsonWriter writer, ulong value)
    {
        writer.PutRaw("\""u8);
        writer.PutUnsigned(value);
        writer.PutRaw("\""u8);
    }

    /// <summary>Writes the number in a string.</summary>
    public static void PutDecimal(ref JsonWriter writer, decimal value)
    {
        writer.PutRaw("\""u8);
        writer.PutDecimal(value);
        writer.PutRaw("\""u8);
    }

    /// <summary>Writes the number, in a string if it is to be or is NaN or infinite.</summary>
    public static void PutDouble(ref JsonWriter writer, double value, bool inString)
    {
        if (!double.IsFinite(value))
        {
            writer.PutRaw(NameOf(value));
            return;
        }

        if (inString)
            writer.PutRaw("\""u8);
        writer.PutDouble(value);
        if (inString)
            writer.PutRaw("\""u8);
    }

    /// <summary>Writes the number, in a string if it is to be or is NaN or infinite.</summary>
    public static void PutSingle(ref JsonWriter writer, float value, bool inString)
    {
        if (!float.IsFinite(value))
        {
            writer.PutRaw(NameOf(value));
            return;
        }

        if (inString)
            writer.PutRaw("\""u8);
        writer.PutSingle(value);
        if (inString)
            writer.PutRaw("\""u8);
    }

    private static bool TryReadName(ReadOnlySpan<byte> text, out double value)
    {
        value = text.SequenceEqual("NaN"u8) ? double.NaN
            : text.SequenceEqual("Infinity"u8) ? double.PositiveInfinity
            : text.SequenceEqual("-Infinity"u8) ? double.NegativeInfinity
            : 0;
        return value != 0;
    }

    private static ReadOnlySpan<byte> NameOf(double value) =>
        double.IsNaN(value) ? "\"NaN\""u8 : value > 0 ? "\"Infinity\""u8 : "\"-Infinity\""u8;
}
