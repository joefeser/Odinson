using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace Odinson.Reading;

// The one place that turns a reader's error into an exception.
internal static class JsonErrors
{
    private const byte LineFeed = (byte)'\n';

    [DoesNotReturn]
    public static void Throw(ReadOnlySpan<byte> json, JsonError error, int position, object? detail)
    {
        ReadOnlySpan<byte> before = json[..position];
        throw Create(error, detail, JsonPath.Find(before), before.Count(LineFeed), ColumnAfter(before));
    }

    // For a value that begins somewhere in a longer document. Apart, as most programs never read one.
    [DoesNotReturn]
    public static void ThrowInside(JsonOrigin origin, ReadOnlySpan<byte> json, JsonError error, int position, object? detail)
    {
        ReadOnlySpan<byte> before = json[..position];
        string path = JsonPath.Find(before);
        if (origin.Index is { } index)
            path = $"$[{index.ToString(CultureInfo.InvariantCulture)}]{path[1..]}";
        int lines = before.Count(LineFeed);
        throw Create(error, detail, path, origin.Line + lines, ColumnAfter(before) + (lines == 0 ? origin.Column : 0));
    }

    private static int ColumnAfter(ReadOnlySpan<byte> before) => before.Length - before.LastIndexOf(LineFeed) - 1;

    private static JsonException Create(JsonError error, object? detail, string path, long line, long column) =>
        new($"{Describe(error, detail)} Path: {path} | LineNumber: {line} | BytePositionInLine: {column}.", path, line, column, detail as Exception);

    private static string Describe(JsonError error, object? detail) => error switch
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
        JsonError.MissingMembers => $"The object lacks required members: {detail}.",
        JsonError.UnlistedKind => $"The object is of a type that is not in the list of derived types: {detail}.",
        JsonError.MissingKind => "The object doesn't say which derived type it is, and the type itself is abstract.",
        JsonError.SecondKind => "The object says twice which type it is.",
        JsonError.ConverterReadWrong => "The converter read too much or not enough.",
        JsonError.ConverterFailed when detail is JsonException thrown && thrown.Message != new JsonException().Message => thrown.Message,
        JsonError.ConverterFailed => "The converter can't use this value.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };
}
