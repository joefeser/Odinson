using System.Text;

namespace Odinson.Generator.Emission;

// Text with indented blocks.
internal sealed class CodeWriter
{
    private readonly StringBuilder _text = new();
    private int _indent;

    public void Line(string text = "")
    {
        if (text.Length > 0)
            _text.Append(' ', _indent * 4).Append(text);
        _text.Append('\n');
    }

    public void Open(string head)
    {
        if (head.Length > 0)
            Line(head);
        Line("{");
        _indent++;
    }

    public void Close(string tail = "")
    {
        _indent--;
        Line($"}}{tail}");
    }

    // For a case's statements, which have no braces.
    public void Indent() => _indent++;

    public void Unindent() => _indent--;

    public override string ToString() => _text.ToString();
}
