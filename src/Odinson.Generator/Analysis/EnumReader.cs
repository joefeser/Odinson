using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Odinson.Generator.Model;

namespace Odinson.Generator.Analysis;

// Reads the names of an enum, in the order of System.Text.Json: by value, and with [Flags] the ones with the most bits first.
internal static class EnumReader
{
    // Null if a name can't be used, with the reason.
    public static EnumModel? Read(INamedTypeSymbol type, out string? problem)
    {
        problem = null;
        bool canCombine = type.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
        var names = new List<EnumNameModel>();
        foreach (IFieldSymbol field in type.GetMembers().OfType<IFieldSymbol>().Where(static field => field.HasConstantValue))
        {
            string? special = new JsonAttributes(field).Argument<string>("JsonStringEnumMemberName");
            if (special is not null && !CanBeName(special, canCombine))
            {
                problem = $"'{special}' can't be the name of '{field.Name}'";
                return null;
            }

            names.Add(new EnumNameModel(special ?? field.Name, ToBits(field.ConstantValue!), IsExact: special is not null));
        }

        (ulong maximum, bool isSigned) = RangeOf(type.EnumUnderlyingType!.SpecialType);
        return new EnumModel(maximum, isSigned, canCombine, new(
            [.. names.OrderBy(name => canCombine ? -CountBits(name.Value) : 0).ThenBy(static name => name.Value)]));
    }

    // White space around a name and commas in it would make it something else.
    private static bool CanBeName(string name, bool canCombine) =>
        name.Length > 0 && !char.IsWhiteSpace(name[0]) && !char.IsWhiteSpace(name[name.Length - 1]) && !(canCombine && name.Contains(",")) && IsText(name);

    private static bool IsText(string name)
    {
        for (int i = 0; i < name.Length; i++)
        {
            if (char.IsSurrogatePair(name, i))
                i++;
            else if (char.IsSurrogate(name[i]))
                return false;
        }

        return true;
    }

    private static ulong ToBits(object value) => value is ulong bits ? bits : unchecked((ulong)Convert.ToInt64(value));

    private static int CountBits(ulong value)
    {
        int count = 0;
        for (; value != 0; value &= value - 1)
            count++;
        return count;
    }

    private static (ulong Maximum, bool IsSigned) RangeOf(SpecialType integer) => integer switch
    {
        SpecialType.System_SByte => ((ulong)sbyte.MaxValue, true),
        SpecialType.System_Int16 => ((ulong)short.MaxValue, true),
        SpecialType.System_Int32 => (int.MaxValue, true),
        SpecialType.System_Int64 => (long.MaxValue, true),
        SpecialType.System_Byte => (byte.MaxValue, false),
        SpecialType.System_UInt16 => (ushort.MaxValue, false),
        SpecialType.System_UInt32 => (uint.MaxValue, false),
        _ => (ulong.MaxValue, false),
    };
}
