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

    // An attribute without a condition ignores always.
    public static int Of(JsonAttributes attributes) =>
        attributes.Has("JsonIgnore") ? attributes.Named<int?>("JsonIgnore", "Condition") ?? Always : Never;

    public static bool IsWritten(JsonAttributes attributes) => Of(attributes) is not (Always or WhenWriting);

    public static WriteMode ToWriteMode(int condition, bool canBeNull) => condition switch
    {
        WhenWritingDefault => canBeNull ? WriteMode.WhenNotNull : WriteMode.WhenNotDefault,
        WhenWritingNull => WriteMode.WhenNotNull,
        WhenWriting => WriteMode.Never,
        _ => WriteMode.Always,
    };
}
