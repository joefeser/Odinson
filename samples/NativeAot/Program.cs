using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Odinson;

// Publish it with: dotnet publish -c Release
// Nothing here is special for Native AOT, and that is the point.
var station = new Station("Oslo", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(1)))
{
    Readings = { ["temperature"] = [-3.5, -4], ["wind"] = [12] },
};
string json = station.ToJson();
Console.WriteLine(json);
Console.WriteLine(Station.FromJson(json)!.Readings["wind"][0]);
Console.Error.WriteLine(RuntimeFeature.IsDynamicCodeSupported ? "This is the JIT." : "This is Native AOT.");

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Station(string Name, DateTimeOffset At)
{
    public Dictionary<string, double[]> Readings { get; init; } = [];
}
