using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Odinson.Generator.Analysis;

// How generated code names a symbol.
internal static class SymbolNames
{
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    // The type itself without the annotation "?", its arguments with theirs.
    public static string Of(ITypeSymbol type) =>
        (type.IsValueType ? type : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated)).ToDisplayString(Format);

    public static string Escape(string name) =>
        SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None ? $"@{name}" : name;
}
