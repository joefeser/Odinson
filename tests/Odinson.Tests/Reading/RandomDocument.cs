using System.Text;

namespace Odinson.Tests.Reading;

// Writes valid documents of every shape, the same ones for the same seed.
internal sealed class RandomDocument(int seed)
{
    private static readonly string[] Texts =
        ["", "a", "name", "é", "€uro", "😀", "\\n", "\\\"", "\\u00e9", "\\ud83d\\ude00", "\\/", "{", "]", ",", ":", "a longer text with spaces", "longer text with an \\t escape"];

    private static readonly string[] Numbers =
        ["0", "-0", "1", "-12", "123456789", "0.5", "-0.25", "1e3", "1E-3", "12.5e+2", "9007199254740993", "1e400"];

    private static readonly string[] Spaces = ["", "", "", " ", "\n", "\r\n\t"];

    private readonly Random _random = new(seed);
    private readonly StringBuilder _json = new();

    public byte[] Write()
    {
        _json.Clear();
        WriteValue(0);
        return Encoding.UTF8.GetBytes(_json.ToString());
    }

    public byte[] Damage(byte[] document)
    {
        byte[] damaged = [.. document];
        damaged[_random.Next(damaged.Length)] = _random.Next(3) switch
        {
            0 => (byte)_random.Next(256),
            1 => (byte)"{}[],:\"\\"[_random.Next(8)],
            _ => (byte)"0123456789eE+-."[_random.Next(15)],
        };
        return damaged;
    }

    private void WriteValue(int depth)
    {
        WriteSpace();
        switch (_random.Next(depth < 5 ? 8 : 5))
        {
            case 0: _json.Append("null"); break;
            case 1: _json.Append(_random.Next(2) == 0 ? "true" : "false"); break;
            case 2: _json.Append(Pick(Numbers)); break;
            case 3 or 4: WriteText(); break;
            case 5: WriteList('[', ']', depth, static (document, inner) => document.WriteValue(inner)); break;
            default:
                WriteList('{', '}', depth, static (document, inner) =>
                {
                    document.WriteSpace();
                    document.WriteText();
                    document.WriteSpace();
                    document._json.Append(':');
                    document.WriteValue(inner);
                });
                break;
        }

        WriteSpace();
    }

    private void WriteList(char open, char close, int depth, Action<RandomDocument, int> writeItem)
    {
        _json.Append(open);
        int count = _random.Next(5);
        for (int i = 0; i < count; i++)
        {
            if (i > 0)
                _json.Append(',');
            writeItem(this, depth + 1);
        }

        if (count == 0)
            WriteSpace();
        _json.Append(close);
    }

    private void WriteText()
    {
        _json.Append('"');
        for (int i = _random.Next(4); i >= 0; i--)
            _json.Append(Pick(Texts));
        _json.Append('"');
    }

    private void WriteSpace() => _json.Append(Pick(Spaces));

    private string Pick(string[] choices) => choices[_random.Next(choices.Length)];
}
