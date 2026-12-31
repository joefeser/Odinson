using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Odinson;

WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.UseUrls("http://localhost:5080");
WebApplication app = builder.Build();
var orders = new ConcurrentDictionary<int, Order>();

app.MapPost("/orders", async (HttpContext context) =>
{
    Order? order;
    try
    {
        order = await Order.FromJsonAsync(context.Request.BodyReader, context.RequestAborted);
    }
    catch (JsonException error)
    {
        return Results.BadRequest(error.Message);
    }

    if (order is null)
        return Results.BadRequest("The body is null.");
    orders[order.Id] = order;
    return Results.Created($"/orders/{order.Id}", null);
});

app.MapGet("/orders/{id:int}", async (int id, HttpContext context) =>
{
    if (!orders.TryGetValue(id, out Order? order))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "application/json";
    await order.WriteJsonAsync(context.Response.BodyWriter, context.RequestAborted);
});

// All of them, sent one after the other.
app.MapGet("/orders", async (HttpContext context) =>
{
    context.Response.ContentType = "application/json";
    IAsyncEnumerable<Order?> all = orders.Values.OrderBy(static order => order.Id).ToAsyncEnumerable();
    await Order.WriteJsonArrayAsync(context.Response.Body, all, context.RequestAborted);
});

app.Run();

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Order(int Id, string Customer, decimal Total);
