using System;
using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// Says what to do about a type that Odinson does not support. Only what is possible for that type: not every type can have [Json].
internal static class UnsupportedTypeAdvice
{
    private const string ConverterOrIgnore = "the member a converter with [JsonConverter], or leave it out with [JsonIgnore].";

    public static string For(ITypeSymbol type, IAssemblySymbol assembly)
    {
        string name = type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString();
        if (type.SpecialType == SpecialType.System_Object || type.TypeKind == TypeKind.Dynamic)
            return $"Use JsonAny in place of '{name}' for any JSON value, or a base type with [JsonDerivedType] if you know the types.";
        if (name is "System.Text.Json.JsonElement" or "System.Text.Json.JsonDocument" || name.StartsWith("System.Text.Json.Nodes.", StringComparison.Ordinal))
            return $"Use JsonAny in place of '{name}'.";
        if (!CanHaveJson(type) || name.StartsWith("System.", StringComparison.Ordinal))
            return "Give " + ConverterOrIgnore;
        return SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, assembly)
            ? $"Mark '{name}' with [Json], or leave the member out with [JsonIgnore]."
            : $"If '{name}' is yours, mark it with [Json]. Else give " + ConverterOrIgnore;
    }

    private static bool CanHaveJson(ITypeSymbol type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, IsGenericType: false } && !ValueClassifier.IsCollection(type);
}
