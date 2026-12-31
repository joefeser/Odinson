namespace Odinson.Generator.Model;

// Everything the emitter needs to know of a [Json] type. It holds no symbols, which would keep whole compilations alive.
internal sealed record TypeModel(string TypeName, string FileName, bool IsValueType)
{
    public string? Namespace { get; init; }

    // Such as "partial record", from the outermost type to the type itself.
    public EquatableArray<string> Declarations { get; init; }

    // In the order in which they are written.
    public EquatableArray<MemberModel> Members { get; init; }

    // A constructor with parameters, or none.
    public bool HasConstructorParameters { get; init; }

    public bool RejectsUnknownMembers { get; init; }

    // The dictionary that keeps unknown members.
    public MemberModel? ExtraMembers { get; init; }

    // The names of members that the type has but does not read. They are not unknown.
    public EquatableArray<string> UnreadNames { get; init; }

    // Whether a base type is a [Json] type too, whose methods this one hides.
    public bool HidesBaseMethods { get; init; }
}
