#if !CLASSES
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

// A comment in a discussion. Its replies have replies.
[Json]
public partial record Comment(int Id, string Author, string Text, DateTimeOffset At, int Likes, List<Comment> Replies);

// Hardly anything but structure: folders in folders.
[Json]
public partial record Folder(int Id, Folder? First, Folder? Second, Folder?[]? More);
#endif
