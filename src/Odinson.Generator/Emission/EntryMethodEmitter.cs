using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes the methods that users call. Each only passes on to the library, so that one that nobody calls can be trimmed.
internal sealed class EntryMethodEmitter(CodeWriter code, TypeModel type)
{
    private const string Bytes = "global::System.ReadOnlySpan<byte>";
    private const string Stream = "global::System.IO.Stream";
    private const string Pipelines = "global::System.IO.Pipelines";
    private const string Task = "global::System.Threading.Tasks.ValueTask";
    private const string AsyncEnumerable = "global::System.Collections.Generic.IAsyncEnumerable";
    private const string Token = "global::System.Threading.CancellationToken cancellationToken = default";

    private const string Holders = "global::Odinson.Documents.JsonHolders";

    // A listed type can't implement IJson, so a holder does, and goes with it to the library.
    private readonly string _source = type.Extensions is null ? "global::Odinson.Documents.JsonSource" : Holders;
    private readonly string _target = type.Extensions is null ? "global::Odinson.Documents.JsonTarget" : Holders;
    private readonly string _elements = type.Extensions is null ? "global::Odinson.Documents.JsonElements" : Holders;
    private readonly string _types = type.Extensions is null ? $"<{type.TypeName}>" : $"<{type.TypeName}, Holder>";
    private readonly string _writtenTypes = type.Extensions is null ? "" : $"<{type.TypeName}, Holder>";

    public void Emit()
    {
        string modifiers = type.HidesBaseMethods ? "new " : "";
        string result = type.IsValueType ? type.TypeName : $"{type.TypeName}?";
        string read = $"public static {modifiers}{result} FromJson";

        // An array converts to a span and to a memory. The attribute makes it take the span.
        Method($"[global::System.Runtime.CompilerServices.OverloadResolutionPriority(1)]\n    {read}({Bytes} utf8Json)",
            $"{_source}.Read{_types}(utf8Json)", "Reads a value from JSON as UTF-8 bytes.");
        Method($"{read}(global::System.ReadOnlyMemory<byte> utf8Json)", $"{_source}.Read{_types}(utf8Json.Span)", "Reads a value from JSON as UTF-8 bytes.");
        Method($"{read}(in global::System.Buffers.ReadOnlySequence<byte> utf8Json)", $"{_source}.Read{_types}(in utf8Json)", "Reads a value from JSON as UTF-8 bytes in segments.");
        Method($"{read}(string json)", $"{_source}.Read{_types}(json)", "Reads a value from JSON text.");
        Method($"{read}({Stream} utf8Json)", $"{_source}.Read{_types}(utf8Json)", "Reads a value from a stream of JSON, to the stream's end.");

        // For a type with [Json] these are in the library.
        if (type.Extensions is not null)
            EmitTryRead(result);

        string readAsync = $"public static {modifiers}{Task}<{result}> FromJsonAsync";
        Method($"{readAsync}({Stream} utf8Json, {Token})", $"{_source}.ReadAsync{_types}(utf8Json, cancellationToken)", "Reads a value from a stream of JSON, to the stream's end.");
        Method($"{readAsync}({Pipelines}.PipeReader utf8Json, {Token})", $"{_source}.ReadAsync{_types}(utf8Json, cancellationToken)", "Reads a value from a pipe of JSON, to the pipe's end.");
        Method($"public static {modifiers}{result}[]? FromJsonArray({Bytes} utf8Json)", $"{_elements}.ReadArray{_types}(utf8Json)", "Reads an array of values from JSON as UTF-8 bytes.");
        Method($"public static {modifiers}{AsyncEnumerable}<{result}> FromJsonArrayAsync({Stream} utf8Json, {Token})",
            $"{_elements}.ReadArrayAsync{_types}(utf8Json, cancellationToken)", "Reads a stream with an array of values, one value at a time.");
        Method($"public static {modifiers}{AsyncEnumerable}<{result}> FromJsonLinesAsync({Stream} utf8Json, {Token})",
            $"{_elements}.ReadLinesAsync{_types}(utf8Json, cancellationToken)", "Reads a stream of JSON lines, one value at a time.");

        string write = $"public {modifiers}";
        Method($"{write}void WriteJson(global::System.Buffers.IBufferWriter<byte> output)", $"{_target}.Write{_writtenTypes}({type.Self}, output)", "Writes the value as JSON.");
        Method($"{write}void WriteJson(global::System.IO.Stream output)", $"{_target}.Write{_writtenTypes}({type.Self}, output)", "Writes the value as JSON.");
        Method($"{write}bool TryWriteJson(global::System.Span<byte> destination, out int bytesWritten)", $"{_target}.TryWrite{_writtenTypes}({type.Self}, destination, out bytesWritten)",
            "Writes the value as JSON into a buffer. False if the buffer is too small.");
        Method($"{write}string ToJson()", $"{_target}.ToText{_writtenTypes}({type.Self})", "The value as JSON text.");
        Method($"{write}byte[] ToJsonUtf8Bytes()", $"{_target}.ToBytes{_writtenTypes}({type.Self})", "The value as JSON in UTF-8 bytes.");
        Method($"{write}{Task} WriteJsonAsync({Stream} output, {Token})", $"{_target}.WriteAsync{_writtenTypes}({type.Self}, output, cancellationToken)", "Writes the value as JSON.");
        Method($"{write}{Task} WriteJsonAsync({Pipelines}.PipeWriter output, {Token})", $"{_target}.WriteAsync{_writtenTypes}({type.Self}, output, cancellationToken)", "Writes the value as JSON.");

        // These take the type itself, so they stand beside a base class's methods and hide none.
        Method($"public static {Task} WriteJsonArrayAsync({Stream} output, {AsyncEnumerable}<{result}> values, {Token})",
            $"{_elements}.WriteArrayAsync{_types}(output, values, cancellationToken)", "Writes values as an array while they come.");
        Method($"public static {Task} WriteJsonLinesAsync({Stream} output, {AsyncEnumerable}<{result}> values, {Token})",
            $"{_elements}.WriteLinesAsync{_types}(output, values, cancellationToken)", "Writes values as JSON lines while they come.");
    }

    private void EmitTryRead(string result)
    {
        foreach ((string source, string position, string form) in new[] { ($"{Bytes} utf8Json", "bytePosition", "JSON as UTF-8 bytes"), ("string json", "position", "JSON text") })
        {
            string argument = source.Substring(source.LastIndexOf(' ') + 1);
            Method($"public static bool TryFromJson({source}, out {result} value)", $"{Holders}.TryRead{_types}({argument}, out value, out _, out _)",
                $"Reads a value from {form}, without an exception if the JSON is wrong or does not fit the type.");
            Method($"public static bool TryFromJson({source}, out {result} value, out global::Odinson.JsonError error, out int {position})",
                $"{Holders}.TryRead{_types}({argument}, out value, out error, out {position})",
                $"Reads a value from {form}, and says what is wrong and where if the JSON is wrong or does not fit the type.");
        }
    }

    private void Method(string declaration, string body, string summary)
    {
        code.Line($"/// <summary>{summary}</summary>");
        foreach (string line in declaration.Split('\n'))
            code.Line(line.Trim());
        code.Line($"    => {body};");
        code.Line();
    }
}
