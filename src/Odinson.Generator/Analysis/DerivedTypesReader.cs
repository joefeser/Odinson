using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Reads a type's list of derived types, which are its [JsonDerivedType] attributes.
internal sealed class DerivedTypesReader(INamedTypeSymbol owner, JsonAttributes attributes)
{
    private const string Attribute = "JsonDerivedType";
    private const string Settings = "JsonPolymorphic";

    private readonly HashSet<ITypeSymbol> _types = new(SymbolEqualityComparer.Default);
    private readonly HashSet<object> _names = [];
    private readonly UnlistedTypeHandling _unlisted = (UnlistedTypeHandling)attributes.Named<int>(Settings, "UnknownDerivedTypeHandling");

    // Why the list can't be used.
    public string? Problem { get; private set; }

    public static bool HasList(INamedTypeSymbol type) => JsonAttributes.All(type, Attribute).Any();

    // Whether the type is in the list of a base type, or has one itself.
    public static bool IsListed(INamedTypeSymbol type) => HasList(type) || Lists(type).Any();

    // The names of the members that say which type an object is, wherever the type is in a list.
    public static IEnumerable<string> MemberNames(INamedTypeSymbol type) =>
        (HasList(type) ? Lists(type).Append(type) : Lists(type)).Select(static list => MemberName(new JsonAttributes(list))).Distinct();

    // The types in the list.
    public IEnumerable<ITypeSymbol> JsonTypes => _types;

    // Null if there is no list, or a problem.
    public DerivedTypesModel? Read()
    {
        DerivedTypeModel[] types = [.. JsonAttributes.All(owner, Attribute).Select(Read).OfType<DerivedTypeModel>()];
        string memberName = MemberName(attributes);
        if (types.Length == 0 && attributes.Has(Settings))
            Problem ??= "it lists none with [JsonDerivedType]";
        else if (types.Length > 0 && !UnicodeText.IsWhole(memberName))
            Problem ??= "the name of the member that says the type has half of a surrogate pair";
        return types.Length == 0 || Problem is not null
            ? null
            : new DerivedTypesModel(memberName, new EquatableArray<DerivedTypeModel>([.. types]))
            {
                Unlisted = _unlisted,
                IgnoresUnknownNames = attributes.Named<bool>(Settings, "IgnoreUnrecognizedTypeDiscriminators"),
            };
    }

    private DerivedTypeModel? Read(AttributeData attribute)
    {
        if (TypeOf(attribute) is not { } type)
            return null;
        object? name = attribute.ConstructorArguments.Length > 1 ? attribute.ConstructorArguments[1].Value : null;
        Problem ??= Check(type, name);
        return new DerivedTypeModel(SymbolNames.Of(type), name as string, name as int?)
        {
            IsAbstract = type.IsAbstract,
            Depth = Upward(type).Count(),
            IsOwner = SymbolEqualityComparer.Default.Equals(type, owner),
        };
    }

    private string? Check(ITypeSymbol type, object? name) =>
        !Upward(type).Contains(owner, SymbolEqualityComparer.Default) ? $"'{type.Name}' doesn't derive from it"
        : !ValueClassifier.HasJsonAttribute(type) ? $"'{type.Name}' has no [Json]"
        : type.IsAbstract && _unlisted != UnlistedTypeHandling.WriteAsNearest ? $"'{type.Name}' is abstract"
        : !_types.Add(type) ? $"'{type.Name}' is listed twice"
        : name is not null && !_names.Add(name) ? $"two of them have the name '{name}'"
        : name is string text && !UnicodeText.IsWhole(text) ? $"the name of '{type.Name}' has half of a surrogate pair"
        : null;

    // The types from the type up that have it in their list.
    private static IEnumerable<ITypeSymbol> Lists(INamedTypeSymbol type) =>
        Upward(type).Where(level => JsonAttributes.All(level, Attribute).Any(attribute => SymbolEqualityComparer.Default.Equals(TypeOf(attribute), type)));

    private static ITypeSymbol? TypeOf(AttributeData attribute) =>
        attribute.ConstructorArguments.Length > 0 ? attribute.ConstructorArguments[0].Value as ITypeSymbol : null;

    private static IEnumerable<ITypeSymbol> Upward(ITypeSymbol type)
    {
        for (ITypeSymbol? level = type; level is not null; level = level.BaseType)
            yield return level;
    }

    private static string MemberName(JsonAttributes attributes) => attributes.Named<string>(Settings, "TypeDiscriminatorPropertyName") ?? "$type";
}
