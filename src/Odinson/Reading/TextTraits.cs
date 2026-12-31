namespace Odinson.Reading;

// What has to be done to a string's bytes before they are text.
[Flags]
internal enum TextTraits
{
    None = 0,
    Escaped = 1,
    NonAscii = 2,
}
