using System.Collections.Generic;
using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Names the variables of a type's members, each differently.
internal sealed class MemberVariables
{
    private readonly Dictionary<MemberModel, string> _names = [];

    public MemberVariables(IEnumerable<MemberModel> members)
    {
        var taken = new HashSet<string>();
        foreach (MemberModel member in members)
        {
            string plain = member.ClrName.TrimStart('@');
            string name = char.ToUpperInvariant(plain[0]) + plain.Substring(1);
            for (int number = 2; !taken.Add(name); number++)
                name = $"{plain}{number}";
            _names[member] = name;
        }
    }

    public string Name(MemberModel member) => _names[member];

    public string Value(MemberModel member) => $"value{_names[member]}";

    public string Label(MemberModel member) => $"Read{_names[member]}";

    public string Flag(MemberModel member) => $"has{_names[member]}";
}
