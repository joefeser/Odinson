using System.Text;
using Odinson.Documents;

namespace Odinson.Tests.Streams;

public sealed class ValueScannerTests
{
    // A bar stands where the value ends.
    [Theory]
    [InlineData("{}|,")]
    [InlineData("[]|]")]
    [InlineData("{\"a\":[1,{\"b\":\"}\"}],\"c\":\"]\"}|}")]
    [InlineData("\"text\"|,")]
    [InlineData("\"\"|\"")]
    [InlineData("\"a \\\" b\"|,\"")]
    [InlineData("\"a \\\\\"|,\"")]
    [InlineData("\"\\\\\\\"\"|\"")]
    [InlineData("{\"a\\\"}\":\"\\\\\"}|\"}")]
    [InlineData("12.5e+3|,")]
    [InlineData("12| ")]
    [InlineData("null|\n")]
    [InlineData("null|]")]
    [InlineData("null|{}")]
    [InlineData("true|\"")]
    [InlineData(",|,")]
    [InlineData("]|]")]
    public void TheEndIsFoundWhereverTheBytesAreSplit(string text)
    {
        int end = text.IndexOf('|');
        byte[] bytes = Encoding.UTF8.GetBytes(text.Remove(end, 1));
        for (int first = 0; first <= bytes.Length; first++)
        {
            for (int second = first; second <= bytes.Length; second++)
            {
                var scanner = new ValueScanner();
                int length = 0;
                bool isFound = false;
                foreach (Range piece in new[] { ..first, first..second, second.. })
                {
                    isFound = scanner.TryFindEnd(bytes.AsSpan()[piece], out int scanned);
                    length += scanned;
                    if (isFound)
                        break;
                }

                Assert.True(isFound);
                Assert.Equal(end, length);
            }
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("\"a")]
    [InlineData("\"a\\\"")]
    [InlineData("[{}")]
    [InlineData("{\"a\":\"}")]
    public void ACutOffValueHasNoEnd(string text)
    {
        var scanner = new ValueScanner();
        Assert.False(scanner.TryFindEnd(Encoding.UTF8.GetBytes(text), out int length));
        Assert.Equal(text.Length, length);
    }

    [Fact]
    public void AValueThatIsTooDeepEndsThere()
    {
        var scanner = new ValueScanner();
        Assert.True(scanner.TryFindEnd(Encoding.UTF8.GetBytes(new string('[', 1000)), out int length));
        Assert.Equal(65, length);
    }
}
