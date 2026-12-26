using System.Text;
using System.Text.RegularExpressions;

namespace AudiobookOrganiser;

public static partial class NameNormaliser
{
    private static readonly HashSet<char> PortableInvalidCharacters = ['<', '>', '"', '/', '\\', '|', '?', '*'];

    public static string NormaliseSegment(string value)
    {
        var normalised = ColonPattern().Replace(value, " - ");
        normalised = SplitDashPattern().Replace(normalised, " - ");
        normalised = RepeatedSpacePattern().Replace(normalised, " ");

        var builder = new StringBuilder(normalised.Length);
        foreach (var character in normalised)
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

    public static string NormaliseFileName(string fileName)
        => NormaliseSegment(fileName);

    public static string NormaliseAuthorName(string author)
    {
        var words = Regex.Split(author.Trim(), @"\s+")
            .Where(word => word.Length > 0)
            .Select(NormaliseInitials);
        return NormaliseSegment(string.Join(" ", words));
    }

    private static string NormaliseInitials(string word)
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
