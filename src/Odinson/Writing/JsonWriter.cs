using System.Buffers;
using System.Buffers.Text;
using System.ComponentModel;
using Odinson.Writing;

namespace Odinson;

/// <summary>Writes JSON as UTF-8 bytes.</summary>
/// <remarks>
/// The methods that begin with Write are for converters and put the commas themselves. Those that begin with Put are for
/// generated code, which knows where commas belong. None of them throws: after an error they do nothing, and the end of
/// the document throws.
/// </remarks>
public ref struct JsonWriter
{
    private const int MaxDepth = 64;
    private const int SmallestRequest = 256;

    // Room for every number.
    private const int LongestNumber = 128;

    private readonly IBufferWriter<byte>? _output;
    private Span<byte> _buffer;
    private int _position;
    private int _depth;
    private JsonWriteError _error;

    // Whether the next value of a converter follows another one.
    private bool _isCommaDue;

    /// <summary>Writes to an output that grows.</summary>
    public JsonWriter(IBufferWriter<byte> output) => _output = output ?? throw new ArgumentNullException(nameof(output));

    // For a value inside a document that is written value by value.
    internal JsonWriter(IBufferWriter<byte> output, int depth)
        : this(output) => _depth = depth;

    /// <summary>Writes into a buffer that does not grow.</summary>
    public JsonWriter(Span<byte> destination) => _buffer = destination;

    /// <summary>Writes the start of an object.</summary>
    public void WriteStartObject() => PutStart((byte)'{');

    /// <summary>Writes the end of an object.</summary>
    public void WriteEndObject() => PutEnd((byte)'}');

    /// <summary>Writes the start of an array.</summary>
    public void WriteStartArray() => PutStart((byte)'[');

    /// <summary>Writes the end of an array.</summary>
    public void WriteEndArray() => PutEnd((byte)']');

    /// <summary>Writes a member's name. Its value comes next.</summary>
    public void WritePropertyName(scoped ReadOnlySpan<char> name)
    {
        BeginValue();
        PutString(name);
        PutRaw(":"u8);
    }

    /// <summary>Writes a string, or null.</summary>
    public void WriteString(string? value)
    {
        BeginValue();
        if (value is null)
            PutRaw("null"u8);
        else
            PutString(value);
        _isCommaDue = true;
    }

    /// <summary>Writes a string.</summary>
    public void WriteString(scoped ReadOnlySpan<char> value)
    {
        BeginValue();
        PutString(value);
        _isCommaDue = true;
    }

    /// <summary>Writes a number.</summary>
    public void WriteNumber(long value)
    {
        BeginValue();
        PutSigned(value);
        _isCommaDue = true;
    }

    /// <summary>Writes a number.</summary>
    public void WriteNumber(ulong value)
    {
        BeginValue();
        PutUnsigned(value);
        _isCommaDue = true;
    }

    /// <summary>Writes a number. NaN and infinity are errors.</summary>
    public void WriteNumber(double value)
    {
        BeginValue();
        PutDouble(value);
        _isCommaDue = true;
    }

    /// <summary>Writes a number. NaN and infinity are errors.</summary>
    public void WriteNumber(float value)
    {
        BeginValue();
        PutSingle(value);
        _isCommaDue = true;
    }

    /// <summary>Writes a number.</summary>
    public void WriteNumber(decimal value)
    {
        BeginValue();
        PutDecimal(value);
        _isCommaDue = true;
    }

    /// <summary>Writes true or false.</summary>
    public void WriteBoolean(bool value)
    {
        BeginValue();
        PutBoolean(value);
        _isCommaDue = true;
    }

    /// <summary>Writes null.</summary>
    public void WriteNull()
    {
        BeginValue();
        PutRaw("null"u8);
        _isCommaDue = true;
    }

    /// <summary>Puts bytes that are JSON already. A comma that belongs here is part of them.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutRaw(scoped ReadOnlySpan<byte> json)
    {
        _isCommaDue = false;
        if (!Reserve(json.Length))
            return;
        json.CopyTo(_buffer[_position..]);
        _position += json.Length;
    }

    /// <summary>Puts the start of an object or array, after a comma if a converter left one due. False after an
    /// error: its content must not be written then, as objects that contain each other never end.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool PutStart(byte open)
    {
        // Without this, objects that contain each other would be visited again and again on the way back.
        if (_error != JsonWriteError.None)
            return false;
        BeginValue();
        if (_depth == MaxDepth)
        {
            Fail(JsonWriteError.TooDeep);
            return false;
        }

        _depth++;
        PutByte(open);
        return true;
    }

    /// <summary>Puts the end of an object or array.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutEnd(byte close)
    {
        _depth--;
        PutByte(close);
        _isCommaDue = true;
    }

    /// <summary>Puts a string.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutString(scoped ReadOnlySpan<char> text)
    {
        PutByte((byte)'"');
        while (!text.IsEmpty && _error == JsonWriteError.None)
        {
            int copied = CopySafe(text, _buffer[_position..]);
            _position += copied;
            text = text[copied..];
            if (text.IsEmpty)
                break;
            if (CharacterEscaper.IsSafe(text[0]))
                Reserve(_output is null ? 1 : text.Length);
            else
                text = text[PutEscape(text)..];
        }

        PutByte((byte)'"');
    }

    /// <summary>Puts a string or null.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutStringOrNull(string? text)
    {
        if (text is null)
            PutRaw("null"u8);
        else
            PutString(text);
    }

    /// <summary>Puts an integer.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutSigned(long value)
    {
        int length;
        while (!Utf8Formatter.TryFormat(value, _buffer[_position..], out length))
        {
            if (!Grow(LongestNumber))
                return;
        }

        _position += length;
    }

    /// <summary>Puts an integer.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutUnsigned(ulong value)
    {
        int length;
        while (!Utf8Formatter.TryFormat(value, _buffer[_position..], out length))
        {
            if (!Grow(LongestNumber))
                return;
        }

        _position += length;
    }

    /// <summary>Puts a number of double precision.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutDouble(double value)
    {
        if (!double.IsFinite(value))
        {
            Fail(JsonWriteError.NotFinite);
            return;
        }

        int length;
        while (!Utf8Formatter.TryFormat(value, _buffer[_position..], out length))
        {
            if (!Grow(LongestNumber))
                return;
        }

        _position += length;
    }

    /// <summary>Puts a number of single precision.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutSingle(float value)
    {
        if (!float.IsFinite(value))
        {
            Fail(JsonWriteError.NotFinite);
            return;
        }

        int length;
        while (!Utf8Formatter.TryFormat(value, _buffer[_position..], out length))
        {
            if (!Grow(LongestNumber))
                return;
        }

        _position += length;
    }

    /// <summary>Puts a decimal number.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutDecimal(decimal value)
    {
        int length;
        while (!Utf8Formatter.TryFormat(value, _buffer[_position..], out length))
        {
            if (!Grow(LongestNumber))
                return;
        }

        _position += length;
    }

    /// <summary>Puts true or false.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PutBoolean(bool value) => PutRaw(value ? "true"u8 : "false"u8);

    /// <summary>Hands the rest to the output. Throws if there was an error.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void End()
    {
        if (_error != JsonWriteError.None)
            JsonWriteErrors.Throw(_error);
        HandOver();
        _buffer = default;
    }

    /// <summary>The number of bytes written into a buffer that does not grow. False if it was too small.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public readonly bool TryEnd(out int bytesWritten)
    {
        bytesWritten = _position;
        if (_error is not (JsonWriteError.None or JsonWriteError.BufferTooSmall))
            JsonWriteErrors.Throw(_error);
        return _error == JsonWriteError.None;
    }

    // Copies characters up to the first one that needs an escape or no longer fits.
    private static int CopySafe(ReadOnlySpan<char> text, Span<byte> destination)
    {
        int limit = Math.Min(text.Length, destination.Length);
        int i = 0;
        while (i < limit && CharacterEscaper.IsSafe(text[i]))
        {
            destination[i] = (byte)text[i];
            i++;
        }

        return i;
    }

    private int PutEscape(scoped ReadOnlySpan<char> text)
    {
        Span<byte> escape = stackalloc byte[CharacterEscaper.MaxLength];
        int read = CharacterEscaper.Escape(text, escape, out int length);
        PutRaw(escape[..length]);
        return read;
    }

    private void BeginValue()
    {
        if (_isCommaDue)
            PutRaw(","u8);
    }

    private void PutByte(byte value)
    {
        if (Reserve(1))
            _buffer[_position++] = value;
        _isCommaDue = false;
    }

    private bool Reserve(int length) => _buffer.Length - _position >= length || Grow(length);

    private bool Grow(int length)
    {
        if (_error != JsonWriteError.None)
            return false;
        if (_output is null)
        {
            Fail(JsonWriteError.BufferTooSmall);
            return false;
        }

        HandOver();
        _buffer = _output.GetSpan(Math.Max(length, SmallestRequest));
        return true;
    }

    // Some outputs take nothing back, not even no bytes, before they have handed out a buffer.
    private void HandOver()
    {
        if (_position > 0)
            _output?.Advance(_position);
        _position = 0;
    }

    // Without a buffer every further call stops at once.
    private void Fail(JsonWriteError error)
    {
        if (_error == JsonWriteError.None)
            _error = error;
        _buffer = default;
        _position = 0;
    }
}
