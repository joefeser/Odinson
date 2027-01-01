using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Says how code can call an init-only setter outside an initializer.
internal static class InitSetterReader
{
    public static InitSetterModel Read(IPropertySymbol property)
    {
        INamedTypeSymbol owner = property.ContainingType;
        IPropertySymbol open = property.OriginalDefinition;
        ITypeParameterSymbol[] parameters = [.. Outward(open.ContainingType).Reverse().SelectMany(static level => level.TypeParameters)];
        if (parameters.Length == 0)
            return new InitSetterModel(SymbolNames.Of(open.ContainingType), SymbolNames.Of(open.Type), owner.IsValueType);

        Dictionary<ITypeParameterSymbol, string> renamed = Rename(parameters);
        string NameOf(ITypeParameterSymbol parameter) =>
            renamed.TryGetValue(parameter, out string? name) ? name : SymbolNames.Escape(parameter.Name);

        return new InitSetterModel(SymbolNames.Of(open.ContainingType, renamed), SymbolNames.Of(open.Type, renamed), owner.IsValueType)
        {
            Parameters = $"<{string.Join(", ", parameters.Select(NameOf))}>",
            Arguments = $"<{string.Join(", ", Outward(owner).Reverse().SelectMany(static level => level.TypeArguments).Select(SymbolNames.Of))}>",
            Constraints = string.Concat(parameters.Select(parameter => Constrain(parameter, NameOf(parameter), renamed))),
        };
    }

    // Nested generic types may reuse a type parameter name; give shadowed ones names of their own.
    private static Dictionary<ITypeParameterSymbol, string> Rename(ITypeParameterSymbol[] parameters)
    {
        var renamed = new Dictionary<ITypeParameterSymbol, string>(SymbolEqualityComparer.Default);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string>? reserved = null;
        foreach (ITypeParameterSymbol parameter in parameters)
        {
            if (seen.Add(parameter.Name))
                continue;
            reserved ??= new HashSet<string>(parameters.Select(static item => item.Name), StringComparer.Ordinal);
            int suffix = 1;
            string candidate;
            do
                candidate = $"{parameter.Name}{suffix++}";
            while (!reserved.Add(candidate));
            renamed[parameter] = SymbolNames.Escape(candidate);
        }

        return renamed;
    }

    private static IEnumerable<INamedTypeSymbol> Outward(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? level = type; level is not null; level = level.ContainingType)
            yield return level;
    }

    // The runtime compares them too.
    private static string Constrain(ITypeParameterSymbol parameter, string name, Dictionary<ITypeParameterSymbol, string> renamed)
    {
        ImmutableArray<string>.Builder constraints = ImmutableArray.CreateBuilder<string>();
        if (parameter.HasUnmanagedTypeConstraint)
            constraints.Add("unmanaged");
        else if (parameter.HasValueTypeConstraint)
            constraints.Add("struct");
        else if (parameter.HasReferenceTypeConstraint)
            constraints.Add("class");
        else if (parameter.HasNotNullConstraint)
            constraints.Add("notnull");
        constraints.AddRange(parameter.ConstraintTypes.Select(type => SymbolNames.Of(type, renamed)));
        if (parameter.HasConstructorConstraint)
            constraints.Add("new()");
        if (parameter.AllowsRefLikeType)
            constraints.Add("allows ref struct");
        return constraints.Count == 0 ? string.Empty : $" where {name} : {string.Join(", ", constraints)}";
    }
}
