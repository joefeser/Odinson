// Both namespaces are imported, so this also shows that [Json] means Odinson's attribute.
using System.Text;
using System.Text.Json.Serialization;
using Odinson;

var order = Order.FromJson("""{"id":7,"lines":[{"sku":"a","quantity":2}],"tags":{"gift":true}}"""u8);
string json = order!.ToJson();
Console.WriteLine(json);
return json == """{"id":7,"lines":[{"sku":"a","quantity":2}],"tags":{"gift":true},"note":null}""" &&
    Order.FromJson(Encoding.UTF8.GetBytes(json))!.Lines[0].Sku == "a" ? 0 : 1;

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Order(int Id, List<Line> Lines, Dictionary<string, bool> Tags)
{
    public string? Note { get; init; }

    [JsonIgnore]
    public int Total => Lines.Sum(static line => line.Quantity);
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Line(string Sku, int Quantity);
