using System.Globalization;
using System.Text;

namespace Odinson.Reading;

// Names the value that stands at the end of a document's valid beginning, such as $.Lines[3].Price.
internal static class JsonPath
{
    private const int InObject = -1;

    public static string Find(ReadOnlySpan<byte> before)
    {
        // For each open object or array: where its text begins in path, and the element's index, or InObject.
        var levels = new Stack<(int Start, int Index)>();
        var path = new StringBuilder("$");
        bool atName = false;
        for (int i = 0; i < before.Length; i++)
        {
            switch (before[i])
            {
                case (byte)'"':
                    int end = StringScanner.FindEnd(before, i + 1, out TextTraits traits, out JsonError error);
                    if (error != JsonError.None)
                        return path.ToString();
                    if (atName)
                        AppendName(path, before[(i + 1)..end], traits);
                    atName = false;
                    i = end;
                    break;
                case (byte)'{':
                    levels.Push((path.Length, InObject));
                    atName = true;
                    break;
                case (byte)'[':
                    levels.Push((path.Length, 0));
                    AppendIndex(path, 0);
                    break;
                case (byte)',':
                    (int start, int index) = levels.Pop();
                    path.Length = start;
                    atName = index == InObject;
                    if (!atName)
                        AppendIndex(path, ++index);
                    levels.Push((start, index));
                    break;
                case (byte)'}' or (byte)']':
                    path.Length = levels.Pop().Start;
                    break;
            }
        }

        return path.ToString();
    }

    private static void AppendIndex(StringBuilder path, int index) =>
        path.Append('[').Append(index.ToString(CultureInfo.InvariantCulture)).Append(']');

    private static void AppendName(StringBuilder path, ReadOnlySpan<byte> raw, TextTraits traits)
    {
        // An invalid name is still worth showing as it stands.
        if (!TextDecoder.TryGetString(raw, traits, out string name))
            name = Encoding.UTF8.GetString(raw);
        if (name.AsSpan().IndexOfAny(" .'\"/[]()\t\n\r\f\b\\") < 0)
            path.Append('.').Append(name);
        else
            path.Append("['").Append(name).Append("']");
    }
}
