using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// The calls that read and write numbers which may stand in strings. Null if the plain ones do.
internal static class NumberCalls
{
    private const string Library = "global::Odinson.Formats.JsonNumber";

    public static string? Read(ValueModel value)
    {
        bool anyNumber = value.Forms.HasFlag(NumberForms.ReadFromString);
        if (!anyNumber && !value.Forms.HasFlag(NumberForms.Named))
            return null;
        return value.Kind switch
        {
            <= ValueKind.Int64 => $"({value.TypeName}){Library}.ReadSigned(ref reader, {value.TypeName}.MaxValue)",
            <= ValueKind.UInt64 => $"({value.TypeName}){Library}.ReadUnsigned(ref reader, {value.TypeName}.MaxValue)",
            ValueKind.Decimal => $"{Library}.ReadDecimal(ref reader)",
            _ => $"{Library}.Read{value.Kind}(ref reader, anyNumber: {(anyNumber ? "true" : "false")})",
        };
    }

    public static string? Write(ValueModel value, string expression)
    {
        bool inString = value.Forms.HasFlag(NumberForms.WriteAsString);
        if (!inString && !value.Forms.HasFlag(NumberForms.Named))
            return null;
        return value.Kind switch
        {
            <= ValueKind.Int64 => $"{Library}.PutSigned(ref writer, {expression});",
            <= ValueKind.UInt64 => $"{Library}.PutUnsigned(ref writer, {expression});",
            ValueKind.Decimal => $"{Library}.PutDecimal(ref writer, {expression});",
            _ => $"{Library}.Put{value.Kind}(ref writer, {expression}, inString: {(inString ? "true" : "false")});",
        };
    }
}
