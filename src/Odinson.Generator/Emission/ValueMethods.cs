using System.Collections.Generic;
using System.Linq;
using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// The methods for collections, converters and enums by name that one type needs. Each kind of value gets one pair, whatever number of
// members have it.
internal sealed class ValueMethods
{
    private readonly List<(ValueModel Value, string Name)> _names = [];

    // Emitting one may ask for further ones, so this grows while it is read.
    public int Count => _names.Count;

    public (ValueModel Value, string Name) this[int index] => _names[index];

    // Such as ListOfString, for ReadListOfString and WriteListOfString.
    public string NameOf(ValueModel value)
    {
        foreach ((ValueModel known, string knownName) in _names)
        {
            if (known == value)
                return knownName;
        }

        string name = value.ReadableName;
        for (int number = 2; _names.Any(known => known.Name == name); number++)
            name = $"{value.ReadableName}{number}";
        _names.Add((value, name));
        return name;
    }
}
