using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Odinson;

// Start samples/WebApi first: it is the server.
using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5080") };

using var content = new ByteArrayContent(new Order(7, "Ada", 12.5m).ToJsonUtf8Bytes());
content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
using HttpResponseMessage created = await http.PostAsync("orders", content);
created.EnsureSuccessStatusCode();

await using Stream stream = await http.GetStreamAsync("orders/7");
Order? order = await Order.FromJsonAsync(stream);
Console.WriteLine(order);

// A long answer, one element at a time.
await using Stream all = await http.GetStreamAsync("orders");
await foreach (Order? each in Order.FromJsonArrayAsync(all))
    Console.WriteLine(each!.Customer);

// What the server says to wrong JSON.
using HttpResponseMessage refused = await http.PostAsync("orders", new StringContent("""{"id":"seven"}"""));
Console.WriteLine($"{refused.StatusCode == HttpStatusCode.BadRequest}: {await refused.Content.ReadAsStringAsync()}");

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Order(int Id, string Customer, decimal Total);
