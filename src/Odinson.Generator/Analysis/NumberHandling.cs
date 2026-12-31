using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Gives a number, or the numbers in a collection, the forms that [JsonNumberHandling] asks for.
internal static class NumberHandling
{
    private const string Attribute = "JsonNumberHandling";

    // A member's own attribute counts, and else the one of its type. Null if the member's own one has no number to act on.
    public static ValueModel? Apply(ValueModel value, JsonAttributes member, JsonAttributes type)
    {
        bool isOwn = member.Has(Attribute);
        var forms = (NumberForms)(isOwn ? member : type).Argument<int>(Attribute);
        ValueModel? changed = value.Kind is ValueKind.Array or ValueKind.List or ValueKind.Set or ValueKind.Dictionary
            ? OfNumber(value.Element!, forms) is { } element ? value with { Element = element } : null
            : OfNumber(value, forms);
        return changed ?? (isOwn ? null : value);
    }

    private static ValueModel? OfNumber(ValueModel value, NumberForms forms)
    {
        if (value.Kind == ValueKind.Nullable)
            return OfNumber(value.Element!, forms) is { } element ? value with { Element = element } : null;
        if (value.Kind is < ValueKind.SByte or > ValueKind.Decimal)
            return null;
        return value with { Forms = value.Kind is ValueKind.Single or ValueKind.Double ? forms : forms & ~NumberForms.Named };
    }
}
