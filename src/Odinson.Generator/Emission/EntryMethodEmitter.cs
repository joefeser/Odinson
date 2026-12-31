using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes the methods that users call. Each only passes on to the library, so that one that nobody calls can be trimmed.
internal sealed class EntryMethodEmitter(CodeWriter code, TypeModel type)
{
    private const string Source = "global::Odinson.Documents.JsonSource";
    private const string Target = "global::Odinson.Documents.JsonTarget";
    private const string Elements = "global::Odinson.Documents.JsonElements";
    private const string Bytes = "global::System.ReadOnlySpan<byte>";
    private const string Stream = "global::System.IO.Stream";
    private const string Pipelines = "global::System.IO.Pipelines";
    private const string Task = "global::System.Threading.Tasks.ValueTask";
    private const string AsyncEnumerable = "global::System.Collections.Generic.IAsyncEnumerable";
    private const string Token = "global::System.Threading.CancellationToken cancellationToken = default";

    public void Emit()
    {
        string modifiers = type.HidesBaseMethods ? "new " : "";
        string result = type.IsValueType ? type.TypeName : $"{type.TypeName}?";
        string read = $"public static {modifiers}{result} FromJson";

        // An array converts to a span and to a memory. The attribute makes it take the span.
        Method($"[global::System.Runtime.CompilerServices.OverloadResolutionPriority(1)]\n    {read}({Bytes} utf8Json)",
            $"{Source}.Read<{type.TypeName}>(utf8Json)", "Reads a value from JSON as UTF-8 bytes.");
        Method($"{read}(global::System.ReadOnlyMemory<byte> utf8Json)", $"{Source}.Read<{type.TypeName}>(utf8Json.Span)", "Reads a value from JSON as UTF-8 bytes.");
        Method($"{read}(in global::System.Buffers.ReadOnlySequence<byte> utf8Json)", $"{Source}.Read<{type.TypeName}>(in utf8Json)", "Reads a value from JSON as UTF-8 bytes in segments.");
        Method($"{read}(string json)", $"{Source}.Read<{type.TypeName}>(json)", "Reads a value from JSON text.");
        Method($"{read}({Stream} utf8Json)", $"{Source}.Read<{type.TypeName}>(utf8Json)", "Reads a value from a stream of JSON, to the stream's end.");

        string readAsync = $"public static {modifiers}{Task}<{result}> FromJsonAsync";
        Method($"{readAsync}({Stream} utf8Json, {Token})", $"{Source}.ReadAsync<{type.TypeName}>(utf8Json, cancellationToken)", "Reads a value from a stream of JSON, to the stream's end.");
        Method($"{readAsync}({Pipelines}.PipeReader utf8Json, {Token})", $"{Source}.ReadAsync<{type.TypeName}>(utf8Json, cancellationToken)", "Reads a value from a pipe of JSON, to the pipe's end.");
        Method($"public static {modifiers}{result}[]? FromJsonArray({Bytes} utf8Json)", $"{Elements}.ReadArray<{type.TypeName}>(utf8Json)", "Reads an array of values from JSON as UTF-8 bytes.");
        Method($"public static {modifiers}{AsyncEnumerable}<{result}> FromJsonArrayAsync({Stream} utf8Json, {Token})",
            $"{Elements}.ReadArrayAsync<{type.TypeName}>(utf8Json, cancellationToken)", "Reads a stream with an array of values, one value at a time.");
        Method($"public static {modifiers}{AsyncEnumerable}<{result}> FromJsonLinesAsync({Stream} utf8Json, {Token})",
            $"{Elements}.ReadLinesAsync<{type.TypeName}>(utf8Json, cancellationToken)", "Reads a stream of JSON lines, one value at a time.");

        string write = $"public {modifiers}";
        Method($"{write}void WriteJson(global::System.Buffers.IBufferWriter<byte> output)", $"{Target}.Write(this, output)", "Writes the value as JSON.");
        Method($"{write}void WriteJson(global::System.IO.Stream output)", $"{Target}.Write(this, output)", "Writes the value as JSON.");
        Method($"{write}bool TryWriteJson(global::System.Span<byte> destination, out int bytesWritten)", $"{Target}.TryWrite(this, destination, out bytesWritten)",
            "Writes the value as JSON into a buffer. False if the buffer is too small.");
        Method($"{write}string ToJson()", $"{Target}.ToText(this)", "The value as JSON text.");
        Method($"{write}byte[] ToJsonUtf8Bytes()", $"{Target}.ToBytes(this)", "The value as JSON in UTF-8 bytes.");
        Method($"{write}{Task} WriteJsonAsync({Stream} output, {Token})", $"{Target}.WriteAsync(this, output, cancellationToken)", "Writes the value as JSON.");
        Method($"{write}{Task} WriteJsonAsync({Pipelines}.PipeWriter output, {Token})", $"{Target}.WriteAsync(this, output, cancellationToken)", "Writes the value as JSON.");

        // These take the type itself, so they stand beside a base class's methods and hide none.
        Method($"public static {Task} WriteJsonArrayAsync({Stream} output, {AsyncEnumerable}<{result}> values, {Token})",
            $"{Elements}.WriteArrayAsync<{type.TypeName}>(output, values, cancellationToken)", "Writes values as an array while they come.");
        Method($"public static {Task} WriteJsonLinesAsync({Stream} output, {AsyncEnumerable}<{result}> values, {Token})",
            $"{Elements}.WriteLinesAsync<{type.TypeName}>(output, values, cancellationToken)", "Writes values as JSON lines while they come.");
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
