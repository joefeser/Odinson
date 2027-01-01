using System.Linq;
using System.Text;
using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes what the methods for enums by name do. Suffix is what the library's methods for one place of a value end in.
internal sealed class EnumBodies(CodeWriter code, Spelling spelling, string suffix) : IValueBodies
{
    private const string Library = "global::Odinson.Formats.JsonEnum";

    public void EmitRead(ValueModel value) =>
        code.Line($"return unchecked(({value.TypeName}){Library}.Read{suffix}(ref reader, {Names(value.Names!, static name => name)}));");

    public void EmitWrite(ValueModel value) =>
        code.Line($"{Library}.Put{suffix}(ref writer, unchecked((ulong)values), {Names(value.Names!, spelling.Escape)});");

    private static string Names(EnumModel model, System.Func<string, string> spell)
    {
        string[] names = [.. model.Names.Select(name => spell(name.Text))];
        int end = 0;
        var ends = names.Zip(model.Names, (name, about) =>
        {
            end += Encoding.UTF8.GetByteCount(name);
            return about.IsExact ? ~end : end;
        });
        return $"new({Literals.Utf8(string.Concat(names))}, [{string.Join(", ", ends)}], [{string.Join(", ", model.Names.Select(static name => name.Value))}], " +
            $"{model.Maximum}, {(model.IsSigned ? "true" : "false")}, {(model.CanCombine ? "true" : "false")})";
    }
}
