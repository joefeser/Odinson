namespace Odinson.Reading;

// An error that only some programs can have. Its text stands where the error is found, so a program that doesn't use the
// feature doesn't contain it.
internal sealed class JsonFault(string message, Exception? cause = null)
{
    public string Message => message;

    public Exception? Cause => cause;
}
