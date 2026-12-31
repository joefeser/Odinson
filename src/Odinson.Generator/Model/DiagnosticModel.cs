using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Odinson.Generator.Model;

// A diagnostic without the syntax tree, which would never be equal to the one of the next edit.
internal sealed record DiagnosticModel(string Id, EquatableArray<string> Arguments, string FilePath, TextSpan Span, LinePositionSpan Lines)
{
    public static DiagnosticModel Create(DiagnosticDescriptor descriptor, Location? location, params string[] arguments)
    {
        FileLinePositionSpan lines = location?.GetLineSpan() ?? default;
        return new DiagnosticModel(descriptor.Id, new EquatableArray<string>([.. arguments]), lines.Path ?? string.Empty,
            location?.SourceSpan ?? default, lines.Span);
    }

    public Diagnostic ToDiagnostic() => Diagnostic.Create(
        Diagnostics.Find(Id),
        FilePath.Length == 0 ? Location.None : Location.Create(FilePath, Span, Lines),
        [.. Arguments]);
}
