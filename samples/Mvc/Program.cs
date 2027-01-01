using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using Odinson;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5080");
builder.Services.AddControllers(static options => new OdinsonFormats().Add<Order>().AddTo(options.InputFormatters, options.OutputFormatters));
WebApplication app = builder.Build();
app.MapControllers();
app.Run();

[ApiController]
[Route("orders")]
public sealed class OrdersController : ControllerBase
{
    private static readonly ConcurrentDictionary<int, Order> s_orders = new();

    [HttpPost]
    public IActionResult Create(Order order)
    {
        s_orders[order.Id] = order;
        return Created($"/orders/{order.Id}", null);
    }

    [HttpGet("{id:int}")]
    public ActionResult<Order> Get(int id) => s_orders.TryGetValue(id, out Order? order) ? order : NotFound();
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial record Order(int Id, string Customer, decimal Total);
