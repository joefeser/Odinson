using System.Text.Json.Serialization;
using Odinson;

// The same code as anywhere else. dotnet run compiles it to WebAssembly and runs it.
Move move = Move.FromJson("""{"piece":"knight","from":"g1","to":"f3"}""")!;
Console.WriteLine($"{move.Piece} to {move.To}");
Console.WriteLine((move with { To = "h3" }).ToJson());

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Move(string Piece, string From, string To);
