using System;
using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// The expression that reads a value.
internal sealed class ValueReadEmitter(ValueMethods methods)
{
    private const string Formats = "global::Odinson.Formats.JsonFormat";

    public string Read(ValueModel value)
    {
        if (value.Kind == ValueKind.String)
            return "reader.ReadStringOrNull()";
        return value.CanBeNull ? $"reader.TryReadNull() ? default({value.TypeName}) : {ReadPresent(value)}" : ReadPresent(value);
    }

    // For a dictionary's key.
    public string ReadKey(ValueModel key) => key.Kind switch
    {
        ValueKind.EnumKey => $"Read{methods.NameOf(key)}(ref reader)",
        ValueKind.String => "reader.ReadKey()",
        >= ValueKind.SByte and <= ValueKind.Int64 => $"({key.TypeName})reader.ReadSignedKey({key.TypeName}.MaxValue)",
        _ => $"({key.TypeName})reader.ReadUnsignedKey({key.TypeName}.MaxValue)",
    };

    private string ReadPresent(ValueModel value) => NumberCalls.Read(value) ?? value.Kind switch
    {
        ValueKind.Boolean => "reader.ReadBoolean()",
        ValueKind.Int64 => "reader.ReadSigned(long.MaxValue)",
        ValueKind.UInt64 => "reader.ReadUnsigned(ulong.MaxValue)",
        ValueKind.SByte or ValueKind.Int16 or ValueKind.Int32 => $"({value.TypeName})reader.ReadSigned({value.TypeName}.MaxValue)",
        ValueKind.Byte or ValueKind.UInt16 or ValueKind.UInt32 => $"({value.TypeName})reader.ReadUnsigned({value.TypeName}.MaxValue)",
        ValueKind.Single => "reader.ReadSingle()",
        ValueKind.Double => "reader.ReadDouble()",
        ValueKind.Decimal => "reader.ReadDecimal()",
        ValueKind.String => "reader.ReadString()",
        ValueKind.Enum => $"({value.TypeName}){ReadPresent(value.Element!)}",
        ValueKind.Nullable => ReadPresent(value.Element!),
        ValueKind.JsonType => value.Extensions is null ? $"{value.TypeName}.ReadJson(ref reader)" : $"global::{value.Extensions}.ReadJsonValue(ref reader)",
        ValueKind.Array or ValueKind.List or ValueKind.Set or ValueKind.Dictionary or ValueKind.Converted or ValueKind.NamedEnum => $"Read{methods.NameOf(value)}(ref reader)",
        ValueKind.Char or ValueKind.Guid or ValueKind.DateTime or ValueKind.DateTimeOffset or ValueKind.DateOnly or ValueKind.TimeOnly or
            ValueKind.TimeSpan or ValueKind.Bytes or ValueKind.Uri or ValueKind.Version => $"{Formats}.Read{value.Kind}(ref reader)",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value.Kind, null),
    };
}
