using System.Text;
using System.Text.RegularExpressions;

namespace AudiobookOrganizer;

public static partial class NameNormalizer
{
    private static readonly HashSet<char> PortableInvalidCharacters = ['<', '>', '"', '/', '\\', '|', '?', '*'];

    public static string NormalizeSegment(string value)
    {
        var normalized = ColonPattern().Replace(value, " - ");
        normalized = SplitDashPattern().Replace(normalized, " - ");
        normalized = RepeatedSpacePattern().Replace(normalized, " ");

        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (char.IsControl(character))
            {
                continue;
            }

            builder.Append(PortableInvalidCharacters.Contains(character) ? '-' : character);
        }

        var result = builder.ToString().Trim().TrimEnd('.');
        if (string.IsNullOrWhiteSpace(result) || result is "." or "..")
        {
            throw new InvalidDataException($"'{value}' does not produce a valid path name.");
        }

        return result;
    }

    public static string NormalizeFileName(string fileName)
        => NormalizeSegment(fileName);

    public static string NormalizeAuthorName(string author)
    {
        var words = Regex.Split(author.Trim(), @"\s+")
            .Where(word => word.Length > 0)
            .Select(NormalizeInitials);
        return NormalizeSegment(string.Join(" ", words));
    }

    private static string NormalizeInitials(string word)
    {
        var parts = word.TrimEnd('.', '-').Split(['.', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1 && parts[0].Length == 1 && char.IsLetter(parts[0][0]))
        {
            return $"{char.ToUpperInvariant(parts[0][0])}.";
        }

        if (parts.Length > 1 && parts.All(part => part.Length == 1 && char.IsLetter(part[0])))
        {
            return string.Join(" ", parts.Select(part => $"{char.ToUpperInvariant(part[0])}."));
        }

        return word;
    }

    [GeneratedRegex(@"\s*:\s*")]
    private static partial Regex ColonPattern();

    [GeneratedRegex(@"(?<=\S)-\s+|\s+-(?=\S)")]
    private static partial Regex SplitDashPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex RepeatedSpacePattern();
}
