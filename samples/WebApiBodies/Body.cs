using System.Reflection;
using System.Text.Json;
using Odinson;

// The body of a request or a response, which Odinson reads and writes. A handler takes one or returns one.
public sealed record Body<T>(T Value) : IBindableFromHttpContext<Body<T>>, IResult
    where T : IJson<T>
{
    public static async ValueTask<Body<T>?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        if (!context.Request.HasJsonContentType())
            throw new BadHttpRequestException("The body is not declared as JSON.", StatusCodes.Status415UnsupportedMediaType);
        try
        {
            T? value = await JsonExtensions.FromJsonAsync<T>(context.Request.BodyReader, context.RequestAborted);
            return value is null ? throw new BadHttpRequestException("The body is null.") : new Body<T>(value);
        }
        catch (JsonException error)
        {
            throw new BadHttpRequestException(error.Message, error);
        }
    }

    public async Task ExecuteAsync(HttpContext context)
    {
        context.Response.ContentType = "application/json";
        await Value.WriteJsonAsync(context.Response.BodyWriter, context.RequestAborted);
    }
}
