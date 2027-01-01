using System;
using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// Says what to do about a type that Odinson does not support. Only what is possible for that type: not every type can have
// [Json] or be listed.
internal static class UnsupportedTypeAdvice
{
    private const string LeaveOut = "or leave the member out with [JsonIgnore].";
    private const string Convert = "ive the member a converter with [JsonConverter], or leave it out with [JsonIgnore].";

    public static string For(ITypeSymbol type, IAssemblySymbol assembly) =>
        Replace(type) ?? Add(type, assembly) switch
        {
            null => $"G{Convert}",
            { IsListing: false } mark => $"{mark.Text}, {LeaveOut}",
            { } listing => $"{listing.Text}, g{Convert}",
        };

    // For what is in a listed collection, which has no member to leave out.
    public static string ForElement(ITypeSymbol type, IAssemblySymbol assembly) =>
        Replace(type) ?? (Add(type, assembly) is { } addition ? $"{addition.Text}." : "Use a type of your own in its place, and mark it with [Json].");

    private static string? Replace(ITypeSymbol type)
    {
        string name = NameOf(type);
        if (type.SpecialType == SpecialType.System_Object || type.TypeKind == TypeKind.Dynamic)
            return $"Use JsonAny in place of '{name}' for any JSON value, or a base type with [JsonDerivedType] if you know the types.";
        return name is "System.Text.Json.JsonElement" or "System.Text.Json.JsonDocument" || name.StartsWith("System.Text.Json.Nodes.", StringComparison.Ordinal)
            ? $"Use JsonAny in place of '{name}'."
            : null;
    }

    private static (string Text, bool IsListing)? Add(ITypeSymbol type, IAssemblySymbol assembly)
    {
        string name = NameOf(type);
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named || ValueClassifier.IsCollection(type) || name.StartsWith("System.", StringComparison.Ordinal))
            return null;
        return !named.IsGenericType && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, assembly)
            ? ($"Mark '{name}' with [Json]", false)
            : ($"List it with [assembly: Json(typeof({name}))]", true);
    }

    private static string NameOf(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString();
}
