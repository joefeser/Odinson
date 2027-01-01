using System.IO.Pipelines;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Formatters;
using Odinson;

// The types that Odinson reads and writes for the controllers. All others stay with System.Text.Json.
public sealed class OdinsonFormats
{
    private readonly Dictionary<Type, Format> _formats = [];

    public OdinsonFormats Add<T>()
        where T : IJson<T>
    {
        _formats[typeof(T)] = new Format<T>();
        return this;
    }

    public void AddTo(FormatterCollection<IInputFormatter> inputs, FormatterCollection<IOutputFormatter> outputs)
    {
        inputs.Insert(0, new Input(_formats));
        outputs.Insert(0, new Output(_formats));
    }

    private abstract class Format
    {
        public abstract ValueTask<object?> ReadAsync(PipeReader body, CancellationToken cancellationToken);

        public abstract ValueTask WriteAsync(object value, PipeWriter body, CancellationToken cancellationToken);
    }

    private sealed class Format<T> : Format
        where T : IJson<T>
    {
        public override async ValueTask<object?> ReadAsync(PipeReader body, CancellationToken cancellationToken) => await JsonExtensions.FromJsonAsync<T>(body, cancellationToken);

        public override ValueTask WriteAsync(object value, PipeWriter body, CancellationToken cancellationToken) => ((T)value).WriteJsonAsync(body, cancellationToken);
    }

    private sealed class Input : InputFormatter
    {
        private readonly Dictionary<Type, Format> _formats;

        public Input(Dictionary<Type, Format> formats)
        {
            _formats = formats;
            SupportedMediaTypes.Add("application/json");
            SupportedMediaTypes.Add("text/json");
            SupportedMediaTypes.Add("application/*+json");
        }

        protected override bool CanReadType(Type type) => _formats.ContainsKey(type);

        public override async Task<InputFormatterResult> ReadRequestBodyAsync(InputFormatterContext context)
        {
            try
            {
                HttpContext http = context.HttpContext;
                object? value = await _formats[context.ModelType].ReadAsync(http.Request.BodyReader, http.RequestAborted);
                return value is null && !context.TreatEmptyInputAsDefaultValue ? InputFormatterResult.NoValue() : InputFormatterResult.Success(value);
            }
            catch (JsonException error)
            {
                // This makes the answer a 400 that says what is wrong.
                context.ModelState.TryAddModelError(context.ModelName, error.Message);
                return InputFormatterResult.Failure();
            }
        }
    }

    private sealed class Output : OutputFormatter
    {
        private readonly Dictionary<Type, Format> _formats;

        public Output(Dictionary<Type, Format> formats)
        {
            _formats = formats;
            SupportedMediaTypes.Add("application/json");
        }

        // Null is left to ASP.NET Core, which answers it with a 204.
        public override bool CanWriteResult(OutputFormatterCanWriteContext context) => context.Object is not null && base.CanWriteResult(context);

        protected override bool CanWriteType(Type? type) => type is not null && _formats.ContainsKey(type);

        public override Task WriteResponseBodyAsync(OutputFormatterWriteContext context) =>
            _formats[context.ObjectType!].WriteAsync(context.Object!, context.HttpContext.Response.BodyWriter, context.HttpContext.RequestAborted).AsTask();
    }
}
