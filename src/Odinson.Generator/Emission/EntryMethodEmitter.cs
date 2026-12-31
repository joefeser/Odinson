using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes the methods that users call. Each only passes on to the library, so that one that nobody calls can be trimmed.
internal sealed class EntryMethodEmitter(CodeWriter code, TypeModel type)
{
    private const string Source = "global::Odinson.Documents.JsonSource";
    private const string Target = "global::Odinson.Documents.JsonTarget";
    private const string Bytes = "global::System.ReadOnlySpan<byte>";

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
        Method($"{read}(global::System.IO.Stream utf8Json)", $"{Source}.Read<{type.TypeName}>(utf8Json)", "Reads a value from a stream of JSON, to the stream's end.");

        string write = $"public {modifiers}";
        Method($"{write}void WriteJson(global::System.Buffers.IBufferWriter<byte> output)", $"{Target}.Write(this, output)", "Writes the value as JSON.");
        Method($"{write}void WriteJson(global::System.IO.Stream output)", $"{Target}.Write(this, output)", "Writes the value as JSON.");
        Method($"{write}bool TryWriteJson(global::System.Span<byte> destination, out int bytesWritten)", $"{Target}.TryWrite(this, destination, out bytesWritten)",
            "Writes the value as JSON into a buffer. False if the buffer is too small.");
        Method($"{write}string ToJson()", $"{Target}.ToText(this)", "The value as JSON text.");
        Method($"{write}byte[] ToJsonUtf8Bytes()", $"{Target}.ToBytes(this)", "The value as JSON in UTF-8 bytes.");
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
