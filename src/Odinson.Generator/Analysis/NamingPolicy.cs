using System.Globalization;
using System.Text;

namespace Odinson.Generator.Analysis;

// Makes JSON names as System.Text.Json's naming policies do. The numbers are those of JsonKnownNamingPolicy.
internal static class NamingPolicy
{
    private const int CamelCase = 1;
    private const int SnakeCaseLower = 2;
    private const int SnakeCaseUpper = 3;
    private const int KebabCaseLower = 4;
    private const int KebabCaseUpper = 5;

    public static string Apply(int policy, string name) => policy switch
    {
        CamelCase => ToCamelCase(name),
        SnakeCaseLower => Separate(name, '_', isLower: true),
        SnakeCaseUpper => Separate(name, '_', isLower: false),
        KebabCaseLower => Separate(name, '-', isLower: true),
        KebabCaseUpper => Separate(name, '-', isLower: false),
        _ => name,
    };

    // Lowers the capitals at the start, but not the one that begins the next word.
    private static string ToCamelCase(string name)
    {
        char[] letters = name.ToCharArray();
        for (int i = 0; i < letters.Length && char.IsUpper(letters[i]); i++)
        {
            bool beginsWord = i > 0 && i + 1 < letters.Length && !char.IsUpper(letters[i + 1]);
            if (beginsWord)
            {
                if (letters[i + 1] == ' ')
                    letters[i] = char.ToLowerInvariant(letters[i]);
                break;
            }

            letters[i] = char.ToLowerInvariant(letters[i]);
        }

        return new string(letters);
    }

    private static string Separate(string name, char separator, bool isLower)
    {
        var result = new StringBuilder();
        var previous = Place.Start;
        for (int i = 0; i < name.Length; i++)
        {
            char letter = name[i];
            UnicodeCategory category = char.GetUnicodeCategory(letter);
            switch (category)
            {
                case UnicodeCategory.UppercaseLetter:
                    bool endsAcronym = previous == Place.Capital && i + 1 < name.Length && char.IsLower(name[i + 1]);
                    if (previous is Place.Small or Place.Separator || endsAcronym)
                        result.Append(separator);
                    result.Append(isLower ? char.ToLowerInvariant(letter) : letter);
                    previous = Place.Capital;
                    break;
                case UnicodeCategory.LowercaseLetter or UnicodeCategory.DecimalDigitNumber:
                    if (previous == Place.Separator)
                        result.Append(separator);
                    result.Append(isLower ? letter : char.ToUpperInvariant(letter));
                    previous = Place.Small;
                    break;
                case UnicodeCategory.SpaceSeparator:
                    if (previous != Place.Start)
                        previous = Place.Separator;
                    break;
                default:
                    result.Append(letter);
                    previous = Place.Start;
                    break;
            }
        }

        return result.ToString();
    }

    private enum Place
    {
        Start,
        Capital,
        Small,
        Separator,
    }
}
