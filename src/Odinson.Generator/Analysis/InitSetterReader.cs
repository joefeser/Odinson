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
        var model = new InitSetterModel(SymbolNames.Of(open.ContainingType), SymbolNames.Of(open.Type), owner.IsValueType);
        return parameters.Length == 0 ? model : model with
        {
            Parameters = $"<{string.Join(", ", parameters.Select(static parameter => SymbolNames.Escape(parameter.Name)))}>",
            Arguments = $"<{string.Join(", ", Outward(owner).Reverse().SelectMany(static level => level.TypeArguments).Select(SymbolNames.Of))}>",
            Constraints = string.Concat(parameters.Select(Constrain)),
        };
    }

    private static IEnumerable<INamedTypeSymbol> Outward(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? level = type; level is not null; level = level.ContainingType)
            yield return level;
    }

    // The runtime compares them too.
    private static string Constrain(ITypeParameterSymbol parameter)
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
        constraints.AddRange(parameter.ConstraintTypes.Select(SymbolNames.Of));
        if (parameter.HasConstructorConstraint)
            constraints.Add("new()");
        if (parameter.AllowsRefLikeType)
            constraints.Add("allows ref struct");
        return constraints.Count == 0 ? string.Empty : $" where {SymbolNames.Escape(parameter.Name)} : {string.Join(", ", constraints)}";
    }
}
