namespace Odinson.Writing;

// Why writing stopped. The writer keeps the first one.
internal enum JsonWriteError
{
    None,
    BufferTooSmall,
    TooDeep,
    NotFinite,
    ConverterWroteWrong,
    InvalidText,
    NoValue,
    UnlistedKind,
}
