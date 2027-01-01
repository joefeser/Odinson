using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Says whether the [Json] types that a type contains fit its setting for objects that contain themselves.
internal sealed class CycleReader(Compilation compilation, int handler, CancellationToken cancellation)
{
    // The numbers of JsonKnownReferenceHandler.
    public const int Unspecified = 0;
    public const int IgnoreCycles = 2;

    // Whether a cycle can be in what a type contains. While its own members are looked at, the answer is yes: a type that
    // comes to itself closes one.
    private readonly Dictionary<ITypeSymbol, bool> _cycles = new(SymbolEqualityComparer.Default);

    // One with another setting would write some cycles as null and stop at others, depending on where they begin. Where no
    // cycle is possible, the setting makes no difference.
    public bool Fits(ITypeSymbol contained) => new JsonSettings(contained).ReferenceHandler == handler || !CanHoldCycle(contained);

    private bool CanHoldCycle(ITypeSymbol type)
    {
        cancellation.ThrowIfCancellationRequested();
        if (!_cycles.TryGetValue(type, out bool known))
        {
            _cycles[type] = true;
            _cycles[type] = known = FindCycle((INamedTypeSymbol)type);
        }

        return known;
    }

    private bool FindCycle(INamedTypeSymbol type)
    {
        var classifier = new ValueClassifier(new ConverterReader(compilation, type), new JsonSettings(type).UseStringEnumConverter);
        foreach (FoundMember member in new MemberFinder(compilation, type).Find().Where(static member => JsonIgnoreConditions.IsWritten(member.Attributes)))
        {
            // A converter can write anything.
            if (HasConverter(classifier.Classify(member.Type, member.Attributes)))
                return true;
        }

        var derived = new DerivedTypesReader(type, new JsonAttributes(type));
        derived.Read();
        return classifier.JsonTypes.Concat(derived.JsonTypes.Where(listed => !SymbolEqualityComparer.Default.Equals(listed, type))).Any(CanHoldCycle);
    }

    private static bool HasConverter(ValueModel? value) => value is not null && (value.Kind == ValueKind.Converted || HasConverter(value.Element));
}
