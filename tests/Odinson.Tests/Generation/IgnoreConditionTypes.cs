using System.Text.Json.Serialization;
using Odinson.Tests.Generation;

[assembly: Json(typeof(Parcel<string>), DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]

namespace Odinson.Tests.Generation;

// Members of each kind, with conditions of their own and without.
public class Sparse
{
    public int Number { get; set; }
    public string? Text { get; set; }
    public int? Maybe { get; set; }
    public TimeSpan Time { get; set; }
    public DayOfWeek Day { get; set; }
    public List<string?>? List { get; set; }
    public Dictionary<string, string?>? Map { get; set; }
    public Dense? Inner { get; set; }
    public string? ReadOnly => Text;

    [JsonInclude]
    public string? Field;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? AlwaysThere { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int AlwaysANumber { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int OwnDefault { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OwnNull { get; set; }

    [JsonIgnore]
    public string? Hidden { get; set; }
}

[Json(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public partial class NullsLeftOut : Sparse;

[Json(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
public partial class DefaultsLeftOut : Sparse;

[Json(DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
public partial class NothingLeftOut : Sparse;

// Its members are written whole wherever it is.
[Json]
public partial class Dense
{
    public string? Text { get; set; }
    public int Number { get; set; }
}

[Json(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public readonly partial record struct NullsLeftOutValue(int Number, string? Text, int? Maybe);

[Json(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, ReferenceHandler = JsonKnownReferenceHandler.IgnoreCycles)]
public partial class SparseLink
{
    public int Id { get; set; }
    public SparseLink? Next { get; set; }
    public List<SparseLink?>? All { get; set; }
}

public class Parcel<T>
{
    public T? Content { get; set; }
    public int Weight { get; set; }
}
