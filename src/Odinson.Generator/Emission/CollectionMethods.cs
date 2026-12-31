using System.Collections.Generic;
using System.Linq;
using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// The methods for collections that one type needs. Each collection's type gets one pair, whatever number of members have it.
internal sealed class CollectionMethods
{
    private readonly List<(ValueModel Collection, string Name)> _names = [];

    // Emitting one may ask for further ones, so this grows while it is read.
    public int Count => _names.Count;

    public (ValueModel Collection, string Name) this[int index] => _names[index];

    // Such as ListOfString, for ReadListOfString and WriteListOfString.
    public string NameOf(ValueModel collection)
    {
        foreach ((ValueModel known, string knownName) in _names)
        {
            if (known == collection)
                return knownName;
        }

        string name = collection.ReadableName;
        for (int number = 2; _names.Any(known => known.Name == name); number++)
            name = $"{collection.ReadableName}{number}";
        _names.Add((collection, name));
        return name;
    }
}
