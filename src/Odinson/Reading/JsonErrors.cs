using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace Odinson.Reading;

// The one place that turns a reader's error into an exception.
internal static class JsonErrors
{
    private const byte LineFeed = (byte)'\n';

    [DoesNotReturn]
    public static void Throw(ReadOnlySpan<byte> json, JsonError error, int position, string? names, JsonOrigin origin = default)
    {
        ReadOnlySpan<byte> before = json[..position];
        string path = JsonPath.Find(before);
        if (origin.Index is { } index)
            path = $"$[{index.ToString(CultureInfo.InvariantCulture)}]{path[1..]}";
        int lines = before.Count(LineFeed);
        long line = origin.Line + lines;
        long column = position - before.LastIndexOf(LineFeed) - 1 + (lines == 0 ? origin.Column : 0);
        throw new JsonException($"{Describe(error, names)} Path: {path} | LineNumber: {line} | BytePositionInLine: {column}.", path, line, column);
    }

    private static string Describe(JsonError error, string? names) => error switch
    {
        JsonError.UnexpectedEnd => "The JSON ends too early.",
        JsonError.UnexpectedByte => "The JSON has something else here than the type expects.",
        JsonError.DataAfterValue => "There is more data after the JSON value.",
        JsonError.TooDeep => "The JSON is nested more than 64 levels deep.",
        JsonError.ControlCharacterInString => "A string contains a control character that is not escaped.",
        JsonError.InvalidEscape => "A string contains an invalid escape.",
        JsonError.InvalidText => "A string contains invalid UTF-8 or half of a surrogate pair.",
        JsonError.InvalidNumber => "This is not a number of the expected kind.",
        JsonError.NumberOutOfRange => "The number does not fit the type.",
        JsonError.InvalidValue => "The string does not have the form that the type needs.",
        JsonError.UnknownMember => "The type has no member of this name.",
        JsonError.MissingMembers => $"The object lacks required members: {names}.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };
}
