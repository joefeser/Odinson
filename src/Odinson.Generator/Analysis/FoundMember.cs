using Microsoft.CodeAnalysis;

namespace Odinson.Generator.Analysis;

// A property or field that takes part in the JSON, with the accessors that Odinson may use.
internal sealed record FoundMember(ISymbol Symbol, ITypeSymbol Type, JsonAttributes Attributes)
{
    public bool CanWrite { get; init; }

    public bool CanRead { get; init; }

    public bool IsInitOnly { get; init; }

    public bool IsRequired { get; init; }

    public bool IsPlain { get; init; }
}
