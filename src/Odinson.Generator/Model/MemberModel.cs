namespace Odinson.Generator.Model;

internal enum ReadMode
{
    // Written only.
    None,

    // Through a parameter of the constructor.
    Constructor,

    // In the object initializer, as it is required.
    Initializer,

    // Assigned to the object.
    Assignment,
}

internal enum WriteMode
{
    Always,
    WhenNotNull,
    WhenNotDefault,
    Never,
}

// ClrName is ready to stand in code. DefaultValue is the constructor parameter's, as code.
internal sealed record MemberModel(string ClrName, string JsonName, ValueModel Value)
{
    public ReadMode Read { get; init; }

    public WriteMode Write { get; init; }

    public bool IsRequired { get; init; }

    // Whether assigning it runs no code of the user.
    public bool IsPlain { get; init; }

    // The type that declares the member if its setter is init-only and has to be called on the finished object.
    public string? InitOwner { get; init; }

    public bool IsInitOwnerValueType { get; init; }

    public string DefaultValue { get; init; } = "default!";

    public int ParameterIndex { get; init; } = -1;
}
