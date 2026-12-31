using System.Collections.Generic;
using System.Linq;
using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes ReadJson. A type with a plain constructor is made first and then filled. Otherwise the values wait in variables
// until all are read, and flags tell which ones came.
internal sealed class ReadMethodEmitter(CodeWriter code, ValueReadEmitter values, TypeModel type)
{
    private const string Failed = "if (reader.Failed)";
    private const string Nothing = "return default!;";

    private readonly bool _isMadeFirst = !type.HasConstructorParameters && !type.Members.Any(static member => member.Read == ReadMode.Initializer);
    private readonly MemberVariables _variables = new(type.Members);

    public void Emit()
    {
        MemberModel[] members = [.. type.Members.Where(static member => member.Read != ReadMode.None)];
        code.Line("/// <summary>Reads one value that is not null. After an error the result means nothing.</summary>");
        code.Open($"public static {(type.HidesBaseMethods ? "new " : "")}{type.TypeName} ReadJson(ref global::Odinson.JsonReader reader)");
        DeclareVariables(members);
        EmitLoop(members);
        EmitRequiredCheck(members);
        EmitResult(members);
        code.Close();
        foreach (MemberModel member in members.Where(static member => member.InitOwner is not null))
            EmitInitSetter(member);
    }

    private void DeclareVariables(MemberModel[] members)
    {
        if (_isMadeFirst)
            code.Line($"var result = new {type.TypeName}();");
        foreach (MemberModel member in members)
        {
            if (!_isMadeFirst)
                code.Line($"{member.Value.TypeName} {_variables.Value(member)} = {member.DefaultValue};");
            if (NeedsFlag(member))
                code.Line($"bool {_variables.Flag(member)} = false;");
        }
    }

    private void EmitLoop(MemberModel[] members)
    {
        code.Open("for (bool more = reader.StartObject(); more; more = reader.NextMember())");
        if (members.Length == 0)
        {
            code.Line("reader.ReadName();");
        }
        else
        {
            code.Line("global::System.ReadOnlySpan<byte> name = reader.ReadName();");
            code.Open("switch (name.Length)");
            foreach (IGrouping<int, MemberModel> sameLength in members.GroupBy(static member => System.Text.Encoding.UTF8.GetByteCount(member.JsonName)).OrderBy(static group => group.Key))
            {
                code.Line($"case {sameLength.Key}:");
                code.Indent();
                foreach (MemberModel member in sameLength)
                    EmitMember(member);
                code.Line("break;");
                code.Unindent();
            }

            code.Close();
        }

        code.Line();
        code.Line(type.RejectsUnknownMembers ? "reader.FailUnknown();" : "reader.Skip();");
        code.Close();
        code.Line();
    }

    private void EmitMember(MemberModel member)
    {
        code.Open($"if (global::System.MemoryExtensions.SequenceEqual(name, {Literals.Utf8(member.JsonName)}))");
        string value = values.Read(member.Value);
        if (!_isMadeFirst)
        {
            code.Line($"{_variables.Value(member)} = {value};");
        }
        else if (member.IsPlain)
        {
            code.Line(Assign(member, value));
        }
        else
        {
            // The setter is the user's code, which must not see a value that was never there.
            code.Line($"{member.Value.TypeName} {_variables.Value(member)} = {value};");
            code.Line(Failed);
            code.Line($"    {Nothing}");
            code.Line(Assign(member, _variables.Value(member)));
        }

        if (NeedsFlag(member))
            code.Line($"{_variables.Flag(member)} = true;");
        code.Line("continue;");
        code.Close();
        code.Line();
    }

    private void EmitRequiredCheck(MemberModel[] members)
    {
        MemberModel[] required = [.. members.Where(static member => member.IsRequired)];
        if (required.Length == 0)
            return;
        code.Line($"if (!({string.Join(" && ", required.Select(_variables.Flag))}))");
        code.Line($"    reader.FailMissing({string.Join(", ", required.Select(member => $"{_variables.Flag(member)} ? null : {Text(member.JsonName)}"))});");
    }

    private void EmitResult(MemberModel[] members)
    {
        if (_isMadeFirst)
        {
            code.Line("return result;");
            return;
        }

        code.Line(Failed);
        code.Line($"    {Nothing}");
        string arguments = string.Join(", ", members.Where(static member => member.Read == ReadMode.Constructor).OrderBy(static member => member.ParameterIndex).Select(_variables.Value));
        string initializers = string.Join(", ", members.Where(static member => member.Read == ReadMode.Initializer).Select(member => $"{member.ClrName} = {_variables.Value(member)}"));
        code.Line($"var result = new {type.TypeName}({arguments}){(initializers.Length == 0 ? "" : $" {{ {initializers} }}")};");
        foreach (MemberModel member in members.Where(static member => member.Read == ReadMode.Assignment))
        {
            code.Line($"if ({_variables.Flag(member)})");
            code.Line($"    {Assign(member, _variables.Value(member))}");
        }

        code.Line("return result;");
    }

    // An init-only setter may only be called if its value came. An object initializer would always call it, and so
    // overwrite the value that the type itself gives the member.
    private void EmitInitSetter(MemberModel member)
    {
        code.Line();
        code.Line($"[global::System.Runtime.CompilerServices.UnsafeAccessor(global::System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = \"set_{member.ClrName.TrimStart('@')}\")]");
        code.Line($"private static extern void Set{_variables.Name(member)}({(member.IsInitOwnerValueType ? "ref " : "")}{member.InitOwner} target, {member.Value.TypeName} value);");
    }

    private string Assign(MemberModel member, string value) => member.InitOwner is null
        ? $"result.{member.ClrName} = {value};"
        : $"Set{_variables.Name(member)}({(member.IsInitOwnerValueType ? "ref " : "")}result, {value});";

    private bool NeedsFlag(MemberModel member) => member.IsRequired || (!_isMadeFirst && member.Read == ReadMode.Assignment);

    private static string Text(string text) => Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(text, quote: true);
}
