using Microsoft.CodeAnalysis;
using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Reads the member with [JsonExtensionData], which keeps the members that its type doesn't know.
internal sealed class ExtraMemberReader(JsonAttributes type, int condition)
{
    private const string Attribute = "JsonExtensionData";

    public static bool IsMarked(FoundMember found) =>
        found.Attributes.Has(Attribute) && JsonIgnoreConditions.Of(found.Attributes) != JsonIgnoreConditions.Always;

    public MemberModel? Member { get; private set; }

    // Null if it can be used, and else why not.
    public string? Read(FoundMember found, bool isParameter)
    {
        string? problem = Member is not null ? "the type has another one"
            : type.Argument<int>("JsonUnmappedMemberHandling") == 1 ? "the type rejects unknown members"
            : !found.Attributes.Has("JsonIgnore") && condition is JsonIgnoreConditions.WhenWriting or JsonIgnoreConditions.WhenReading ?
                "the type ignores its members when writing or reading"
            : isParameter ? "it is set through the constructor"
            : found.IsRequired || found.Attributes.Has("JsonRequired") ? "it is required"
            : !IsDictionary(found.Type) ? "its type is not Dictionary<string, JsonAny> or IDictionary<string, JsonAny>"
            : !found.CanRead || !found.CanWrite ? "it needs a getter and a setter"
            : null;
        if (problem is null)
            Member = Create(found);
        return problem;
    }

    private static MemberModel Create(FoundMember found) =>
        new(SymbolNames.Escape(found.Symbol.Name), string.Empty, new ValueModel(ValueKind.Dictionary, SymbolNames.Of(found.Type), found.Type.Name, CanBeNull: true))
        {
            Read = ReadMode.Assignment,
            IsPlain = found.IsPlain,
            InitSetter = found.IsInitOnly ? InitSetterReader.Read((IPropertySymbol)found.Symbol) : null,
        };

    private static bool IsDictionary(ITypeSymbol type) =>
        type is INamedTypeSymbol { MetadataName: "Dictionary`2" or "IDictionary`2" } dictionary &&
        dictionary.ContainingNamespace.ToDisplayString() == "System.Collections.Generic" &&
        dictionary.TypeArguments[0].SpecialType == SpecialType.System_String &&
        dictionary.TypeArguments[1].ToDisplayString() == WellKnownNames.Value;
}
