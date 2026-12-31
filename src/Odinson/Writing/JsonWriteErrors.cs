using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Odinson.Writing;

// The one place that turns a writer's error into an exception, of the type System.Text.Json throws.
internal static class JsonWriteErrors
{
    [DoesNotReturn]
    public static void Throw(JsonWriteError error) => throw (error switch
    {
        JsonWriteError.BufferTooSmall => new ArgumentException("The JSON does not fit the buffer."),
        JsonWriteError.TooDeep => new JsonException("The object is nested more than 64 levels deep. It may refer to itself."),
        JsonWriteError.ConverterWroteWrong => new JsonException("The converter wrote too much or not enough."),
        JsonWriteError.InvalidText => new JsonException("A JsonValue holds text that is not valid UTF-8 or half of a surrogate pair."),
        JsonWriteError.NoValue => new InvalidOperationException("A JsonValue without a value can't be written."),
        JsonWriteError.UnlistedKind => new NotSupportedException("The object is of a type that is not in the list of derived types."),
        JsonWriteError.NotFinite => new ArgumentException("JSON has no number for NaN or infinity."),
        _ => new ArgumentOutOfRangeException(nameof(error), error, null),
    });
}
