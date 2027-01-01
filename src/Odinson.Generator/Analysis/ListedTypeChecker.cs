using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// Says why a type can't be listed, and what a listed one has that gets in the way of Odinson's methods.
internal sealed class ListedTypeChecker(Compilation compilation, TypeList list)
{
    private static readonly string[] MethodNames =
    [
        "FromJson", "TryFromJson", "FromJsonAsync", "FromJsonArray", "FromJsonArrayAsync", "FromJsonLinesAsync", "ReadJson",
        "ToJson", "ToJsonUtf8Bytes", "WriteJson", "TryWriteJson", "WriteJsonAsync", "WriteJsonArrayAsync", "WriteJsonLinesAsync",
    ];

    // Null if it can be listed.
    public string? FindProblem(AttributeData attribute, ITypeSymbol type) => type switch
    {
        _ when !ReferenceEquals(list.AttributeOf(type), attribute) => "it is listed twice",
        _ when ValueClassifier.HasJsonAttribute(type) => "it has [Json] itself, so it needs no place in the list",
        INamedTypeSymbol { IsUnboundGenericType: true } => $"it has no type arguments. List each type that you use, such as {WithArgument((INamedTypeSymbol)type)}",
        IArrayTypeSymbol => "C# has no methods on an array's type. List the type of its elements and use its FromJsonArray, or list a List",
        INamedTypeSymbol { IsTupleType: true } => "it is a tuple",
        INamedTypeSymbol named when ValueClassifier.IsKnownCollection(named) => null,
        INamedTypeSymbol { SpecialType: not SpecialType.System_String } named when ValueClassifier.IsCollection(named) =>
            "it is a collection that Odinson doesn't know. It knows List, HashSet and Dictionary, and their interfaces",
        INamedTypeSymbol named when IsOfSystem(named) => "it is a type of .NET. Members can have the usual ones without a list",
        { TypeKind: TypeKind.Enum } => "it is an enum. Members can have one without a list",
        { TypeKind: not (TypeKind.Class or TypeKind.Struct) } => "it is neither a class nor a struct",
        INamedTypeSymbol named when Bases(named).FirstOrDefault(ValueClassifier.HasJsonAttribute) is { } marked =>
            $"its base '{marked.Name}' has [Json], so calls would go to the base's methods. Mark the type itself with [Json]",
        INamedTypeSymbol named when DerivedTypesReader.HasList(named) => "it has a list of derived types, which needs [Json] on the type itself",
        _ => null,
    };

    // The names of the type's own methods, which the compiler takes before an extension's.
    public IEnumerable<string> FindOwnMethods(INamedTypeSymbol type) =>
        MethodNames.Where(name => Bases(type).Prepend(type).Any(level => level.GetMembers(name).Any(member => compilation.IsSymbolAccessibleWithin(member, compilation.Assembly))));

    private static string WithArgument(INamedTypeSymbol type) => $"{type.Name}<{string.Join(", ", type.TypeParameters.Select(static _ => "int"))}>";

    private static bool IsOfSystem(INamedTypeSymbol type)
    {
        string space = type.ContainingNamespace.ToDisplayString();
        return space == "System" || space.StartsWith("System.", StringComparison.Ordinal);
    }

    private static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? level = type.BaseType; level is not null; level = level.BaseType)
            yield return level;
    }
}
