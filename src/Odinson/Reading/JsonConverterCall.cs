using System.ComponentModel;

namespace Odinson.Reading;

/// <summary>Where a converter was called. For generated code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public readonly struct JsonConverterCall
{
    internal JsonConverterCall(int position, int floor)
    {
        Position = position;
        Floor = floor;
    }

    // Where its value begins.
    internal int Position { get; }

    // The floor of the converter around this one.
    internal int Floor { get; }
}
