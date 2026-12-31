using System.ComponentModel;

namespace Odinson.Formats;

/// <summary>For generated code: the member that says which derived type an object is.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public ref struct JsonKind
{
    private readonly ReadOnlySpan<byte> _name;

    // Without it, a member with an empty name would be this one where none is expected.
    private readonly bool _isExpected;
    private bool _isPassed;

    /// <summary>Expects a member of this name.</summary>
    public JsonKind(ReadOnlySpan<byte> name)
    {
        _name = name;
        _isExpected = true;
    }

    /// <summary>Looks through the object that comes next, wherever the member stands in it. The reader stays where it is.</summary>
    /// <returns>The value as JSON without escapes, so a string is in quotes. Empty if there is none.</returns>
    public static ReadOnlySpan<byte> Find(scoped ref JsonReader reader, scoped ReadOnlySpan<byte> name)
    {
        // An error ends the search. Reading the object finds it again.
        JsonReader ahead = reader;
        for (bool more = ahead.StartObject(); more; more = ahead.NextMember())
        {
            if (ahead.ReadName().SequenceEqual(name))
                return Unescape(ahead.ReadRaw());
            ahead.Skip();
        }

        return default;
    }

    /// <summary>Passes over the value that comes next if this is the member's name.</summary>
    public bool Skip(ref JsonReader reader, scoped ReadOnlySpan<byte> name)
    {
        if (!_isExpected || !name.SequenceEqual(_name))
            return false;
        if (_isPassed)
            reader.FailSecondKind();
        _isPassed = true;
        reader.Skip();
        return true;
    }

    private static ReadOnlySpan<byte> Unescape(ReadOnlySpan<byte> json)
    {
        if (!json.Contains((byte)'\\'))
            return json;
        var reader = new JsonReader(json);
        ReadOnlySpan<byte> text = reader.ReadText();
        return reader.Failed ? json : (byte[])[(byte)'"', .. text, (byte)'"'];
    }
}
