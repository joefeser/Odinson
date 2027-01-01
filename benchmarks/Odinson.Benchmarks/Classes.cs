#if CLASSES
namespace Odinson.Benchmarks;

// The types of Records.cs as plain classes with settable properties, for -p:Types=Classes. Both libraries use the constructor
// without parameters. The other one is for the documents.
[Json]
public partial class Event
{
    public Event()
    {
    }

    internal Event(int quantity)
    {
        Quantity = quantity;
    }

    public int Quantity { get; set; }
}

[Json]
public partial class Order
{
    public Order()
    {
    }

    internal Order(int id, string customer, DateTimeOffset at, decimal total, bool paid, List<OrderLine> lines, Dictionary<string, string> tags)
    {
        Id = id;
        Customer = customer;
        At = at;
        Total = total;
        Paid = paid;
        Lines = lines;
        Tags = tags;
    }

    public int Id { get; set; }

    public string Customer { get; set; } = "";

    public DateTimeOffset At { get; set; }

    public decimal Total { get; set; }

    public bool Paid { get; set; }

    public List<OrderLine> Lines { get; set; } = [];

    public Dictionary<string, string> Tags { get; set; } = [];
}

[Json]
public partial class OrderLine
{
    public OrderLine()
    {
    }

    internal OrderLine(string sku, string name, int quantity, decimal price, double? weight)
    {
        Sku = sku;
        Name = name;
        Quantity = quantity;
        Price = price;
        Weight = weight;
    }

    public string Sku { get; set; } = "";

    public string Name { get; set; } = "";

    public int Quantity { get; set; }

    public decimal Price { get; set; }

    public double? Weight { get; set; }
}

[Json]
public partial class Catalog
{
    public Catalog()
    {
    }

    internal Catalog(List<Order> orders)
    {
        Orders = orders;
    }

    public List<Order> Orders { get; set; } = [];
}

[Json]
public partial class Comment
{
    public Comment()
    {
    }

    internal Comment(int id, string author, string text, DateTimeOffset at, int likes, List<Comment> replies)
    {
        Id = id;
        Author = author;
        Text = text;
        At = at;
        Likes = likes;
        Replies = replies;
    }

    public int Id { get; set; }

    public string Author { get; set; } = "";

    public string Text { get; set; } = "";

    public DateTimeOffset At { get; set; }

    public int Likes { get; set; }

    public List<Comment> Replies { get; set; } = [];
}

[Json]
public partial class Folder
{
    public Folder()
    {
    }

    internal Folder(int id, Folder? first, Folder? second, Folder?[]? more)
    {
        Id = id;
        First = first;
        Second = second;
        More = more;
    }

    public int Id { get; set; }

    public Folder? First { get; set; }

    public Folder? Second { get; set; }

    public Folder?[]? More { get; set; }
}
#endif
