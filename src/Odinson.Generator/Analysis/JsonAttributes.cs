using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// The System.Text.Json attributes of a symbol, by their names without "Attribute".
internal sealed class JsonAttributes
{
    private const string Suffix = "Attribute";

    // The ones that Odinson knows, on types and members alike.
    private static readonly HashSet<string> Supported =
    [
        "JsonPropertyName", "JsonIgnore", "JsonInclude", "JsonRequired", "JsonConstructor", "JsonPropertyOrder", "JsonUnmappedMemberHandling",
    ];

    private readonly Dictionary<string, AttributeData> _attributes = [];

    public JsonAttributes(ISymbol symbol)
    {
        foreach (AttributeData attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is { } type && IsSerializationAttribute(type))
                _attributes[type.Name.Substring(0, type.Name.Length - Suffix.Length)] = attribute;
        }
    }

    public IEnumerable<string> Unsupported => _attributes.Keys.Where(static name => !Supported.Contains(name)).OrderBy(static name => name, System.StringComparer.Ordinal);

    public bool Has(string name) => _attributes.ContainsKey(name);

    // The constructor's only argument, or the default if there is none.
    public T? Argument<T>(string name) =>
        _attributes.TryGetValue(name, out AttributeData? attribute) && attribute.ConstructorArguments.Length == 1 &&
        attribute.ConstructorArguments[0].Value is T value ? value : default;

    public T? Named<T>(string name, string property) =>
        _attributes.TryGetValue(name, out AttributeData? attribute) &&
        attribute.NamedArguments.FirstOrDefault(argument => argument.Key == property).Value.Value is T value ? value : default;

    private static bool IsSerializationAttribute(INamedTypeSymbol type) =>
        type.Name.EndsWith(Suffix, System.StringComparison.Ordinal) && type.ContainingNamespace.ToDisplayString() == WellKnownNames.AttributeNamespace;
}
