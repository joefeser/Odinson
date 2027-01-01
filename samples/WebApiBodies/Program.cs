using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using Odinson;

WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.UseUrls("http://localhost:5080");
WebApplication app = builder.Build();
var orders = new ConcurrentDictionary<int, Order>();

// What is wrong with a body is the answer.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (BadHttpRequestException error)
    {
        await Results.Text(error.Message, statusCode: error.StatusCode).ExecuteAsync(context);
    }
});

app.MapPost("/orders", (Body<Order> body) =>
{
    Order order = body.Value;
    orders[order.Id] = order;
    return Results.Created($"/orders/{order.Id}", null);
});

app.MapGet("/orders/{id:int}", (int id) =>
    orders.TryGetValue(id, out Order? order) ? new Body<Order>(order) : Results.NotFound());

app.Run();

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Order(int Id, string Customer, decimal Total);
