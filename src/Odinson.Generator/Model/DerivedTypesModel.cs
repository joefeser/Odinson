namespace Odinson.Generator.Model;

// The list of derived types that a value may be of, and the name of the member that says which.
internal sealed record DerivedTypesModel(string MemberName, EquatableArray<DerivedTypeModel> Types)
{
    public UnlistedTypeHandling Unlisted { get; init; }

    // A name that no type has is as good as none.
    public bool IgnoresUnknownNames { get; init; }
}

// Its name in JSON is a text or a number. A type without one is only written.
internal sealed record DerivedTypeModel(string TypeName, string? Text, int? Number)
{
    public bool HasName => Text is not null || Number is not null;

    public bool IsAbstract { get; init; }

    // How many types it derives from.
    public int Depth { get; init; }

    // The type with the list may be in it too.
    public bool IsOwner { get; init; }
}

// What to do with an object whose type is not in the list. The values are those of JsonUnknownDerivedTypeHandling.
internal enum UnlistedTypeHandling
{
    Fail,
    WriteAsBase,
    WriteAsNearest,
}
