namespace Odinson.Generator.Analysis;

internal static class UnicodeText
{
    // Whether the text has no half of a surrogate pair, which UTF-8 can't hold.
    public static bool IsWhole(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsSurrogatePair(text, i))
                i++;
            else if (char.IsSurrogate(text[i]))
                return false;
        }

        return true;
    }
}
