namespace Odinson.Generator.Model;

// The type of a member or an element. TypeName is how code names it; ReadableName goes into the names of methods.
internal sealed record ValueModel(ValueKind Kind, string TypeName, string ReadableName, bool CanBeNull)
{
    // An array's, a list's or a dictionary's element, a nullable type's value, or the integer under an enum.
    public ValueModel? Element { get; init; }

    public ValueModel? Key { get; init; }

    // Whether objects can be in it, so that it can be part of a cycle. A converter can write anything.
    public bool CanHoldObjects { get; init; }

    // The class with the methods of a type that is listed and not marked.
    public string? Extensions { get; init; }

    // The type whose Read and Write methods stand for the value.
    public string? Converter { get; init; }

    // Of a number.
    public NumberForms Forms { get; init; }

    // Of an enum that JSON holds by name.
    public EnumModel? Names { get; init; }
}
