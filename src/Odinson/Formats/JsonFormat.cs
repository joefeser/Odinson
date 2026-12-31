using System.Buffers;
using System.Buffers.Text;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Odinson.Reading;

namespace Odinson.Formats;

/// <summary>For generated code: the types that JSON holds as strings.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class JsonFormat
{
    private const int GuidLength = 36;
    private const int Quotes = 2;
    private const int LongestTimeSpan = 26;
    private const int LongestEscapedTime = 64;

    /// <summary>Reads a string of one character.</summary>
    public static char ReadChar(ref JsonReader reader)
    {
        string text = reader.ReadString();
        if (text.Length == 1)
            return text[0];
        reader.FailValue();
        return default;
    }

    /// <summary>Reads a GUID in its form with hyphens.</summary>
    public static Guid ReadGuid(ref JsonReader reader)
    {
        ReadOnlySpan<byte> text = reader.ReadText();
        if (text.Length == GuidLength && Utf8Parser.TryParse(text, out Guid value, out int length) && length == GuidLength)
            return value;
        reader.FailValue();
        return default;
    }

    /// <summary>Reads an ISO 8601 time.</summary>
    public static DateTime ReadDateTime(ref JsonReader reader)
    {
        if (TryReadTime(ref reader, out DateTime time, out TimeSpan? offset, out bool isUtc))
        {
            if (offset is null)
                return time;
            if (isUtc)
                return DateTime.SpecifyKind(time, DateTimeKind.Utc);
            if (TryAddOffset(time, offset.GetValueOrDefault(), out DateTimeOffset value))
                return value.LocalDateTime;
        }

        reader.FailValue();
        return default;
    }

    /// <summary>Reads an ISO 8601 time. Without an offset it is local.</summary>
    public static DateTimeOffset ReadDateTimeOffset(ref JsonReader reader)
    {
        if (TryReadTime(ref reader, out DateTime time, out TimeSpan? offset, out _) &&
            TryAddOffset(time, offset ?? TimeZoneInfo.Local.GetUtcOffset(time), out DateTimeOffset value))
            return value;
        reader.FailValue();
        return default;
    }

    // The + of an offset is an escape in what Odinson and System.Text.Json write, so escapes are not rare here.
    [SkipLocalsInit] // Only the bytes that TryUnescape has written are read.
    private static bool TryReadTime(ref JsonReader reader, out DateTime time, out TimeSpan? offset, out bool isUtc)
    {
        ReadOnlySpan<byte> raw = reader.ReadRawText(out bool isEscaped);
        if (!isEscaped)
            return IsoDateTimeParser.TryParse(raw, out time, out offset, out isUtc);

        Span<byte> text = raw.Length <= LongestEscapedTime ? stackalloc byte[LongestEscapedTime] : new byte[raw.Length];
        if (TextDecoder.TryUnescape(raw, text, out int length))
            return IsoDateTimeParser.TryParse(text[..length], out time, out offset, out isUtc);
        (time, offset, isUtc) = (default, null, false);
        return false;
    }

    /// <summary>Reads a date such as 2024-01-31.</summary>
    public static DateOnly ReadDateOnly(ref JsonReader reader)
    {
        ReadOnlySpan<byte> text = reader.ReadText();
        if (text.Length == IsoDateTimeFormatter.DateLength && IsoDateTimeParser.TryParseDate(text, out DateTime date))
            return DateOnly.FromDateTime(date);
        reader.FailValue();
        return default;
    }

    /// <summary>Reads a time of day such as 23:59:59.</summary>
    public static TimeOnly ReadTimeOnly(ref JsonReader reader)
    {
        ReadOnlySpan<byte> text = reader.ReadText();
        int separator = text.IndexOfAny((byte)'.', (byte)':');
        if (separator > 0 && text[separator] == ':' && text[0] != '-' && TryParse(text, out TimeSpan value) && value < TimeSpan.FromDays(1))
            return TimeOnly.FromTimeSpan(value);
        reader.FailValue();
        return default;
    }

    /// <summary>Reads a time span such as 1.23:59:59.</summary>
    public static TimeSpan ReadTimeSpan(ref JsonReader reader)
    {
        if (TryParse(reader.ReadText(), out TimeSpan value))
            return value;
        reader.FailValue();
        return default;
    }

    /// <summary>Reads Base64.</summary>
    public static byte[] ReadBytes(ref JsonReader reader)
    {
        ReadOnlySpan<byte> text = reader.ReadText();
        byte[] bytes = new byte[Base64.GetMaxDecodedFromUtf8Length(text.Length)];
        if (Base64.DecodeFromUtf8(text, bytes, out int read, out int length) == OperationStatus.Done && read == text.Length)
            return length == bytes.Length ? bytes : bytes[..length];
        reader.FailValue();
        return [];
    }

    /// <summary>Reads a URI, absolute or relative.</summary>
    public static Uri? ReadUri(ref JsonReader reader)
    {
        if (Uri.TryCreate(reader.ReadString(), UriKind.RelativeOrAbsolute, out Uri? value))
            return value;
        reader.FailValue();
        return null;
    }

    /// <summary>Reads a version such as 1.2.3.</summary>
    public static Version? ReadVersion(ref JsonReader reader)
    {
        string text = reader.ReadString();
        if (text.Length > 0 && char.IsAsciiDigit(text[0]) && char.IsAsciiDigit(text[^1]) && Version.TryParse(text, out Version? value))
            return value;
        reader.FailValue();
        return null;
    }

    /// <summary>Puts a string of one character.</summary>
    public static void PutChar(ref JsonWriter writer, char value) => writer.PutString([value]);

    /// <summary>Puts a GUID.</summary>
    public static void PutGuid(ref JsonWriter writer, Guid value)
    {
        Span<byte> text = stackalloc byte[GuidLength + Quotes];
        Utf8Formatter.TryFormat(value, text[1..], out int length);
        PutText(ref writer, text, length);
    }

    /// <summary>Puts a time.</summary>
    public static void PutDateTime(ref JsonWriter writer, DateTime value)
    {
        Span<byte> text = stackalloc byte[IsoDateTimeFormatter.MaxLength + Quotes];
        PutText(ref writer, text, IsoDateTimeFormatter.Format(value, text[1..]));
    }

    /// <summary>Puts a time with its offset.</summary>
    public static void PutDateTimeOffset(ref JsonWriter writer, DateTimeOffset value)
    {
        Span<byte> text = stackalloc byte[IsoDateTimeFormatter.MaxLength + Quotes];
        PutText(ref writer, text, IsoDateTimeFormatter.Format(value, text[1..]));
    }

    /// <summary>Puts a date.</summary>
    public static void PutDateOnly(ref JsonWriter writer, DateOnly value)
    {
        Span<byte> text = stackalloc byte[IsoDateTimeFormatter.DateLength + Quotes];
        IsoDateTimeFormatter.FormatDate(value, text[1..]);
        PutText(ref writer, text, IsoDateTimeFormatter.DateLength);
    }

    /// <summary>Puts a time of day.</summary>
    public static void PutTimeOnly(ref JsonWriter writer, TimeOnly value) => PutTimeSpan(ref writer, value.ToTimeSpan());

    /// <summary>Puts a time span.</summary>
    public static void PutTimeSpan(ref JsonWriter writer, TimeSpan value)
    {
        Span<byte> text = stackalloc byte[LongestTimeSpan + Quotes];
        Utf8Formatter.TryFormat(value, text[1..], out int length, 'c');
        PutText(ref writer, text, length);
    }

    /// <summary>Puts bytes as Base64.</summary>
    [SkipLocalsInit] // Only what the encoder has written is read.
    public static void PutBytes(ref JsonWriter writer, scoped ReadOnlySpan<byte> value)
    {
        // A piece of whole groups needs no padding, so the pieces join.
        const int Piece = 192;
        Span<byte> text = stackalloc byte[Piece / 3 * 4];
        writer.PutRaw("\""u8);
        while (!value.IsEmpty)
        {
            ReadOnlySpan<byte> piece = value[..Math.Min(Piece, value.Length)];
            Base64.EncodeToUtf8(piece, text, out _, out int length);
            writer.PutRaw(text[..length]);
            value = value[piece.Length..];
        }

        writer.PutRaw("\""u8);
    }

    // The text stands after a place for the quote before it, and needs no escapes.
    private static void PutText(ref JsonWriter writer, scoped Span<byte> text, int length)
    {
        text[0] = (byte)'"';
        text[length + 1] = (byte)'"';
        writer.PutRaw(text[..(length + Quotes)]);
    }

    // Utf8Parser also takes white space before the value, which is wrong here.
    private static bool TryParse(ReadOnlySpan<byte> text, out TimeSpan value)
    {
        value = default;
        return !text.IsEmpty && (text[0] == '-' || (uint)(text[0] - '0') <= 9) &&
            Utf8Parser.TryParse(text, out value, out int length, 'c') && length == text.Length;
    }

    private static bool TryAddOffset(DateTime time, TimeSpan offset, out DateTimeOffset value)
    {
        long utc = time.Ticks - offset.Ticks;
        bool exists = utc >= DateTime.MinValue.Ticks && utc <= DateTime.MaxValue.Ticks;
        value = exists ? new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Unspecified), offset) : default;
        return exists;
    }
}
