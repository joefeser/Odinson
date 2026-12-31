using System.Linq;
using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// Chooses the constructor as System.Text.Json does: the marked one, else one without parameters, else the only public one.
internal static class ConstructorSelector
{
    // Null if there is no choice. A struct always has the one without parameters.
    public static IMethodSymbol? Select(INamedTypeSymbol type)
    {
        IMethodSymbol[] all = [.. type.InstanceConstructors.Where(static constructor => !IsCopy(constructor))];
        IMethodSymbol[] marked = [.. all.Where(static constructor => new JsonAttributes(constructor).Has("JsonConstructor"))];
        if (marked.Length > 0)
            return marked.Length == 1 ? marked[0] : null;

        IMethodSymbol[] open = [.. all.Where(static constructor => constructor.DeclaredAccessibility == Accessibility.Public)];
        return open.FirstOrDefault(static constructor => constructor.Parameters.IsEmpty) ?? (open.Length == 1 ? open[0] : null);
    }

    private static bool IsCopy(IMethodSymbol constructor) =>
        constructor.ContainingType.IsRecord && constructor.Parameters.Length == 1 &&
        SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, constructor.ContainingType);
}
