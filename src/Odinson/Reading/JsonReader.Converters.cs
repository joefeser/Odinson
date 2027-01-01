using System.ComponentModel;
using System.Text.Json;
using Odinson.Documents;
using Odinson.Formats;
using Odinson.Reading;

namespace Odinson;

// What a converter calls. Unlike the methods for generated code, these throw at the first error, so that a converter
// never sees a value that isn't in the document.
public ref partial struct JsonReader
{
    /// <summary>What kind of value comes next. Undefined at the end and where no value can begin.</summary>
    public JsonValueKind PeekValueKind() => Peek() switch
    {
        '{' => JsonValueKind.Object,
        '[' => JsonValueKind.Array,
        '"' => JsonValueKind.String,
        't' => JsonValueKind.True,
        'f' => JsonValueKind.False,
        'n' => JsonValueKind.Null,
        '-' or (>= '0' and <= '9') => JsonValueKind.Number,
        _ => JsonValueKind.Undefined,
    };

    /// <summary>Reads null if it comes next.</summary>
    public bool TryGetNull()
    {
        bool isNull = TryReadNull();
        if (isNull)
            EndScalar();
        ThrowIfFailed();
        return isNull;
    }

    /// <summary>Reads true or false.</summary>
    public bool GetBoolean()
    {
        bool value = ReadBoolean();
        EndScalar();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads an integer.</summary>
    public int GetInt32()
    {
        int value = (int)ReadSigned(int.MaxValue);
        EndInteger();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads an integer.</summary>
    public long GetInt64()
    {
        long value = ReadSigned(long.MaxValue);
        EndInteger();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads an integer that is not negative.</summary>
    public ulong GetUInt64()
    {
        ulong value = ReadUnsigned(ulong.MaxValue);
        EndInteger();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads a number.</summary>
    public float GetSingle()
    {
        float value = ReadSingle();
        EndScalar();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads a number.</summary>
    public double GetDouble()
    {
        double value = ReadDouble();
        EndScalar();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads a number.</summary>
    public decimal GetDecimal()
    {
        decimal value = ReadDecimal();
        EndScalar();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads a string or null.</summary>
    public string? GetString()
    {
        string? value = ReadStringOrNull();
        ThrowIfFailed();
        return value;
    }

    /// <summary>Reads a value of a type with [Json], or null.</summary>
    public T? GetValue<T>()
        where T : IJson<T>
    {
        T? value = JsonSource.ReadValue<T>(ref this);
        ThrowIfFailed();
        return value;
    }

    /// <summary>Passes over a value of any kind.</summary>
    public void SkipValue()
    {
        Skip();
        ThrowIfFailed();
    }

    /// <summary>Goes into an object. True if it has a first property: <see cref="GetPropertyName"/> comes next.</summary>
    public bool EnterObject()
    {
        bool any = StartObject();
        ThrowIfFailed();
        return any;
    }

    /// <summary>Goes to the object's next property. False at its end, which is read then.</summary>
    public bool NextProperty()
    {
        StayInside();
        bool any = NextMember();
        ThrowIfFailed();
        return any;
    }

    /// <summary>Reads a property's name as UTF-8. Its value comes next.</summary>
    public ReadOnlySpan<byte> GetPropertyName()
    {
        ReadOnlySpan<byte> name = ReadName();
        ThrowIfFailed();
        return name;
    }

    /// <summary>Goes into an array. True if it has a first item, which comes next.</summary>
    public bool EnterArray()
    {
        bool any = StartArray();
        ThrowIfFailed();
        return any;
    }

    /// <summary>Goes to the array's next item. False at its end, which is read then.</summary>
    public bool NextItem()
    {
        StayInside();
        bool any = NextElement();
        ThrowIfFailed();
        return any;
    }

    /// <summary>Comes before a converter's call.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public JsonConverterCall StartConverter()
    {
        Peek();
        var call = new JsonConverterCall(_floor, _position);
        _floor = _depth;
        return call;
    }

    /// <summary>Comes after a converter's call. Stops if it did not read exactly one value.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void EndConverter(JsonConverterCall call)
    {
        if (!Failed && (_position == call.Position || _depth != _floor))
            Fail(JsonError.ConverterFailed, ReadWrong(), call.Position);
        _floor = call.Floor;
    }

    /// <summary>Whether an exception that a converter threw still lacks its place in the document.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public readonly bool CanLocate(JsonException error) => error.Path is null;

    /// <summary>Stops at the value that a converter threw this exception for, or at an earlier error if there was one.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void FailConverter(JsonConverterCall call, JsonException error)
    {
        // An exception that got no text has one that says nothing.
        bool saysWhy = error.Message != new JsonException().Message;
        Fail(JsonError.ConverterFailed, new JsonFault(saysWhy ? error.Message : "The converter can't use this value.", error), call.Position);
    }

    // Stops here because of an exception that no converter's call has caught, unless the reader has thrown it for an error of its own.
    internal void FailThrown() => Fail(JsonError.ConverterFailed);

    // The methods for generated code leave a fraction or an exponent for the next call to stop at. A converter would see
    // the digits before it as the value.
    private void EndInteger()
    {
        if (_position < _json.Length && _json[_position] is (byte)'.' or (byte)'e' or (byte)'E')
            Fail(JsonError.InvalidNumber);
        EndScalar();
    }

    // The same for what else can't follow a number or a word, as in 1x or truex.
    private void EndScalar()
    {
        if (_position < _json.Length && _json[_position] is not (<= (byte)' ' or (byte)',' or (byte)']' or (byte)'}'))
            Fail(JsonError.UnexpectedByte);
    }

    private static JsonFault ReadWrong() => new("The converter read too much or not enough.");

    private void StayInside()
    {
        if (_depth > _floor)
            return;
        Fail(JsonError.ConverterFailed, ReadWrong(), _position);
        ThrowIfFailed();
    }
}
