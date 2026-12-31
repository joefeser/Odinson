namespace Odinson.Generator.Emission;

// The calls that begin and end an object or a collection. If cycles are ignored, the first one looks whether it is open already.
internal readonly struct NestingCalls(bool ignoresCycles)
{
    public string Start(char open, string value) => ignoresCycles ? $"writer.PutStartUnlessOpen((byte)'{open}', {value})" : $"writer.PutStart((byte)'{open}')";

    public string End(char close) => $"writer.{(ignoresCycles ? "PutEndOfOpen" : "PutEnd")}((byte)'{close}')";
}
