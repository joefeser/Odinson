namespace Odinson.Writing;

// The objects and collections that are open around a value, with a place for each level of nesting. A level whose value can't
// be part of a cycle leaves its place empty. There are at most 64, so a search through them needs no hashes.
internal struct OpenObjects
{
    private const int SmallestLength = 8;

    // Null until there is one.
    private object?[]? _levels;

    // By reference, whatever Equals says.
    public readonly bool Contain(object value)
    {
        foreach (object? open in _levels.AsSpan())
        {
            if (ReferenceEquals(open, value))
                return true;
        }

        return false;
    }

    public void Add(object value, int level)
    {
        if (_levels is null || level >= _levels.Length)
            Array.Resize(ref _levels, Math.Max(SmallestLength, level * 2));
        _levels[level] = value;
    }

    // Otherwise it would seem to be around the next value of the same level.
    public readonly void Remove(int level) => _levels![level] = null;
}
