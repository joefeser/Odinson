using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Odinson.Generator.Analysis;

// Finds the members that System.Text.Json takes, in its order: the type's own before its base's, properties before fields.
// The code that uses them is in the user, which is the type itself or an assembly.
internal sealed class MemberFinder(Compilation compilation, INamedTypeSymbol type, ISymbol user)
{
    public IEnumerable<FoundMember> Find()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (INamedTypeSymbol? current = type; current is not null && current.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType); current = current.BaseType)
        {
            foreach (ISymbol member in current.GetMembers().OrderBy(static member => member is IFieldSymbol))
            {
                if (member.IsStatic || member.IsImplicitlyDeclared || Read(member) is not { } found || !seen.Add(member.Name))
                    continue;
                yield return found;
            }
        }
    }

    // Null if it has no part in the JSON.
    private FoundMember? Read(ISymbol member)
    {
        var attributes = new JsonAttributes(member);
        bool isIncluded = attributes.Has("JsonInclude");
        switch (member)
        {
            case IPropertySymbol { IsIndexer: false, ExplicitInterfaceImplementations.IsEmpty: true } property:
                bool isPublic = property.GetMethod?.DeclaredAccessibility == Accessibility.Public || property.SetMethod?.DeclaredAccessibility == Accessibility.Public;
                if (!isPublic && !isIncluded)
                    return null;
                return new FoundMember(property, property.Type, attributes)
                {
                    CanWrite = CanUse(property.GetMethod, isIncluded),
                    CanRead = CanUse(property.SetMethod, isIncluded),
                    IsPartlyHidden = isIncluded && (IsHidden(property.GetMethod) || IsHidden(property.SetMethod)),
                    IsInitOnly = property.SetMethod?.IsInitOnly == true,
                    IsRequired = property.IsRequired,
                    IsPlain = IsAutomatic(property),
                };
            case IFieldSymbol field when isIncluded:
                bool isAccessible = compilation.IsSymbolAccessibleWithin(field, user);
                return new FoundMember(field, field.Type, attributes)
                {
                    CanWrite = isAccessible,
                    CanRead = isAccessible && !field.IsReadOnly,
                    IsRequired = field.IsRequired,
                    IsPlain = true,
                };
            default:
                return null;
        }
    }

    private bool CanUse(IMethodSymbol? accessor, bool isIncluded) =>
        accessor is not null && (accessor.DeclaredAccessibility == Accessibility.Public || (isIncluded && !IsHidden(accessor)));

    private bool IsHidden(IMethodSymbol? accessor) => accessor is not null && !compilation.IsSymbolAccessibleWithin(accessor, user);

    // Whether the compiler wrote the setter. It is unknown for a property of another assembly.
    private static bool IsAutomatic(IPropertySymbol property) => property.DeclaringSyntaxReferences.Any(static reference => reference.GetSyntax() switch
    {
        ParameterSyntax => true,
        PropertyDeclarationSyntax { AccessorList: { } accessors } => accessors.Accessors.Any(static accessor =>
            accessor.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration && accessor.Body is null && accessor.ExpressionBody is null),
        _ => false,
    });
}
