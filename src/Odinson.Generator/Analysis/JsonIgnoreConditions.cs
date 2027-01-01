using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// The numbers of JsonIgnoreCondition.
internal static class JsonIgnoreConditions
{
    public const int Never = 0;
    public const int Always = 1;
    public const int WhenWritingDefault = 2;
    public const int WhenWritingNull = 3;
    public const int WhenWriting = 4;
    public const int WhenReading = 5;

    // What an attribute says, or the type's condition. One without a condition ignores always.
    public static int Of(JsonAttributes attributes, int ofType = Never) =>
        attributes.Has("JsonIgnore") ? attributes.Named<int?>("JsonIgnore", "Condition") ?? Always : ofType;

    // For the members without a condition of their own. The attribute on the type comes before the option, which has no effect
    // with the conditions that don't look at the value, as in System.Text.Json.
    public static int OfType(JsonAttributes attributes, JsonSettings settings) =>
        Of(attributes, settings.DefaultIgnoreCondition is var option and not (WhenWriting or WhenReading) ? option : Never);

    public static bool IsWritten(JsonAttributes attributes, int ofType) => Of(attributes, ofType) is not (Always or WhenWriting);

    public static WriteMode ToWriteMode(int condition, bool canBeNull) => condition switch
    {
        WhenWritingDefault => canBeNull ? WriteMode.WhenNotNull : WriteMode.WhenNotDefault,
        WhenWritingNull => WriteMode.WhenNotNull,
        WhenWriting => WriteMode.Never,
        _ => WriteMode.Always,
    };
}
