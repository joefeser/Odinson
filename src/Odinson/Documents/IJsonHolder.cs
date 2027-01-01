using System.ComponentModel;

namespace Odinson.Documents;

/// <summary>For generated code: holds a value of a type that can't implement <see cref="IJson{TSelf}"/> itself, or null.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IJsonHolder<T, TSelf> : IJson<TSelf>
    where TSelf : struct, IJsonHolder<T, TSelf>
{
    /// <summary>The value.</summary>
    T? Value { get; }

    /// <summary>Holds a value.</summary>
    static abstract TSelf Hold(T? value);
}
