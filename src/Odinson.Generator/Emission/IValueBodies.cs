using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes what a pair of methods for one kind of value does. The parameters are "reader", and "writer" with "values".
internal interface IValueBodies
{
    void EmitRead(ValueModel value);

    void EmitWrite(ValueModel value);
}
