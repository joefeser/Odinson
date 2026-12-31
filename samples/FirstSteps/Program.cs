using System.Text.Json;
using System.Text.Json.Serialization;
using Odinson;

// From JSON to objects.
Playlist playlist = Playlist.FromJson("""
    {
      "title": "Thunder",
      "tracks": [
        { "artist": "AC/DC", "name": "Thunderstruck", "length": "00:04:52" },
        { "artist": "Imagine Dragons", "name": "Thunder", "length": "00:03:07", "rating": 4 }
      ]
    }
    """)!;
Console.WriteLine($"{playlist.Title}: {playlist.Tracks.Count} tracks, {playlist.Length}");

// Change them and write them again.
playlist.Tracks.Add(new Track("Prince", "Thunder", new TimeSpan(0, 5, 45)) { Rating = 5 });
Console.WriteLine(playlist.ToJson());

// Wrong JSON says where it is wrong.
try
{
    Playlist.FromJson("""{"title":"Rain","tracks":[{"artist":"Toto","name":"Africa","length":"long"}]}""");
}
catch (JsonException error)
{
    Console.WriteLine($"Wrong at {error.Path}");
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Playlist(string Title, List<Track> Tracks)
{
    [JsonIgnore]
    public TimeSpan Length => new(Tracks.Sum(static track => track.Length.Ticks));
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Track(string Artist, string Name, TimeSpan Length)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Rating { get; init; }
}
