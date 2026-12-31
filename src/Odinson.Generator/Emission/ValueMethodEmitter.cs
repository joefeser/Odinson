using Odinson.Generator.Model;

namespace Odinson.Generator.Emission;

// Writes the methods for collections and converters.
internal sealed class ValueMethodEmitter(CodeWriter code, ValueMethods methods, IValueBodies collections, IValueBodies converters)
{
    public void Emit()
    {
        for (int i = 0; i < methods.Count; i++)
        {
            (ValueModel value, string name) = methods[i];
            IValueBodies bodies = value.Kind == ValueKind.Converted ? converters : collections;
            code.Line();
            code.Open($"private static {value.TypeName} Read{name}(ref global::Odinson.JsonReader reader)");
            bodies.EmitRead(value);
            code.Close();
            code.Line();
            code.Open($"private static void Write{name}(ref global::Odinson.JsonWriter writer, {value.TypeName} values)");
            bodies.EmitWrite(value);
            code.Close();
        }
    }
}
