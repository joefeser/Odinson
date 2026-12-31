using System.ComponentModel;

namespace Odinson.Formats;

/// <summary>Where a converter was called. For generated code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public readonly struct JsonConverterCall
{
    internal JsonConverterCall(int floor, int position = 0)
    {
        Floor = floor;
        Position = position;
    }

    // The floor of the converter around this one.
    internal int Floor { get; }

    // Where its value begins. Only a reader needs it.
    internal int Position { get; }
}
