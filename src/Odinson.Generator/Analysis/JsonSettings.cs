using System.Linq;
using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// What a type's [Json] attribute says.
internal sealed class JsonSettings(ITypeSymbol type)
{
    private readonly AttributeData _attribute = type.GetAttributes().First(static attribute => attribute.AttributeClass?.ToDisplayString() == WellKnownNames.JsonAttribute);

    public int PropertyNamingPolicy => Named("PropertyNamingPolicy") as int? ?? 0;

    // The number of a JsonKnownReferenceHandler.
    public int ReferenceHandler => Named("ReferenceHandler") as int? ?? 0;

    public bool UseStringEnumConverter => Named("UseStringEnumConverter") is true;

    private object? Named(string property) => _attribute.NamedArguments.FirstOrDefault(argument => argument.Key == property).Value.Value;
}
