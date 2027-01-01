using System.Text.Json.Serialization;

namespace Odinson.Tests.Generation;

// Init-only members in generic base classes.
public class Base<T>
{
    public List<T>? Items { get; init; }

    public T? First { get; init; }

    public Dictionary<string, T>? ByName { get; init; }

    public int Next { get; init; } = 3;
}

[Json]
public partial class OfReferences : Base<Line>
{
    public int Own { get; init; }
}

[Json]
public partial class OfValues : Base<int>
{
    public int Own { get; init; }
}

[Json]
public partial class OfNullables : Base<int?>;

[Json]
public partial class OfLists : Base<List<int>>;

public class RequiredBase<T>
{
    public required T Id { get; init; }

    public required string Name { get; init; }

    public T[]? Rest { get; init; }
}

[Json]
public partial class OfRequired : RequiredBase<long>;

public static class Around<TOuter>
    where TOuter : notnull
{
    public class Inside<TInner>
    {
        public TOuter? Outer { get; init; }

        public TInner? Inner { get; init; }

        public Dictionary<TOuter, TInner[]>? Both { get; init; }
    }
}

[Json]
public partial class OfNested : Around<string>.Inside<short>;

public class Middle<T> : Base<T[]>
{
    public string[]? Level { get; init; }
}

[Json]
public partial class OfBaseOfBase : Middle<int>;

public class ExtraBase<T>
{
    public T? Value { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonAny>? More { get; init; }
}

[Json]
public partial class OfExtra : ExtraBase<int>;
