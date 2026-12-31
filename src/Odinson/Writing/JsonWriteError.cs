namespace Odinson.Writing;

// Why writing stopped. The writer keeps the first one.
internal enum JsonWriteError : byte
{
    None,
    BufferTooSmall,
    TooDeep,
    NotFinite,

    // Only some programs can have it. Its exception is made where it is found, so that the others don't contain it.
    Other,
}
