namespace Odinson.Generator.Model;

// What the constructor always gets for a parameter: the parameter's default value, or its type's.
internal sealed record ConstantArgumentModel(int ParameterIndex, string Value);
