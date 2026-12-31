using System.Text.Json.Serialization;

namespace Odinson.Benchmarks;

// The same types for both libraries: [Json] is Odinson's, the context below is System.Text.Json's source generator.
[Json]
public partial record Event(int Quantity);

[Json]
public partial record Order(int Id, string Customer, DateTimeOffset At, decimal Total, bool Paid, List<OrderLine> Lines, Dictionary<string, string> Tags);

[Json]
public partial record OrderLine(string Sku, string Name, int Quantity, decimal Price, double? Weight);

[Json]
public partial record Catalog(List<Order> Orders);

[JsonSerializable(typeof(Event))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Catalog))]
internal sealed partial class DocumentContext : JsonSerializerContext;

internal static class Documents
{
    private const int LineCount = 8;
    private const int OrderCount = 1000;

    public static Event Event { get; } = new(17);

    public static Order Order { get; } = CreateOrder(1);

    public static Catalog Catalog { get; } = new([.. Enumerable.Range(1, OrderCount).Select(CreateOrder)]);

    public static Account Account { get; } = SampleAccount.Create();

    public static Comment Discussion { get; } = SampleDiscussion.Create();

    // 60 objects in each other.
    public static Folder Chain { get; } = SampleFolders.CreateChain(60);

    // 3,906 objects.
    public static Folder Tree { get; } = SampleFolders.CreateTree(width: 5, depth: 6);

    public static Department Departments { get; } = SampleDepartments.Create();

    private static Order CreateOrder(int id) => new(
        id, $"Customer {id}", new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero).AddMinutes(id), 12.95m * id, id % 3 == 0,
        [.. Enumerable.Range(1, LineCount).Select(line => new OrderLine($"SKU-{id}-{line}", line % 4 == 0 ? "Käse \"mild\"" : "Plain thing", line, 1.25m * line, line % 2 == 0 ? null : line / 8.0))],
        new Dictionary<string, string> { ["channel"] = "web", ["region"] = "north" });
}
