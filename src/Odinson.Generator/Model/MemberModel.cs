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

// The type that declares an init-only setter, and the setter's value. The runtime finds the setter of a generic type only by
// its open form, such as Page<T> and T[], from a class with the same type parameters.
internal sealed record InitSetterModel(string OwnerName, string ValueName, bool IsOwnerValueType)
{
    // Such as <T>, with the arguments that stand for it and its constraints. Empty if the type is not generic.
    public string Parameters { get; init; } = string.Empty;

    public string Arguments { get; init; } = string.Empty;

    public string Constraints { get; init; } = string.Empty;
}

// ClrName is ready to stand in code. DefaultValue is the constructor parameter's, as code.
internal sealed record MemberModel(string ClrName, string JsonName, ValueModel Value)
{
    public ReadMode Read { get; init; }

    public WriteMode Write { get; init; }

    public bool IsRequired { get; init; }

    // Whether assigning it runs no code of the user.
    public bool IsPlain { get; init; }

    // Set if the setter is init-only and has to be called on the finished object.
    public InitSetterModel? InitSetter { get; init; }

    public string DefaultValue { get; init; } = "default!";

    public int ParameterIndex { get; init; } = -1;
}
