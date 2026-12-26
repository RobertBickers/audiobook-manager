using TagLib;

namespace AudiobookOrganiser;

public sealed class TagLibMetadataReader : IAudioMetadataReader
{
    public AudiobookMetadata Read(string filePath)
    {
        using var audioFile = TagLib.File.Create(filePath);
        var tag = audioFile.Tag;
        var author = FirstNonEmpty(tag.AlbumArtists) ?? FirstNonEmpty(tag.Performers);
        var book = NonEmpty(tag.Album) ?? NonEmpty(tag.Title);
        var series = ReadSeries(audioFile) ?? NonEmpty(tag.Grouping);

        if (author is null || book is null)
        {
            var missing = string.Join(" and ", new[]
            {
                author is null ? "author" : null,
                book is null ? "book title" : null
            }.Where(value => value is not null));
            throw new InvalidDataException($"Missing {missing} metadata.");
        }

        return new AudiobookMetadata(author, series, book);
    }

    private static string? ReadSeries(TagLib.File audioFile)
    {
        if (audioFile.GetTag(TagTypes.Id3v2, false) is not TagLib.Id3v2.Tag id3Tag)
        {
            return null;
        }

        var frame = id3Tag.GetFrames<TagLib.Id3v2.UserTextInformationFrame>()
            .FirstOrDefault(candidate => string.Equals(candidate.Description, "Series", StringComparison.OrdinalIgnoreCase));
        return frame?.Text?
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .FirstOrDefault();
    }

    private static string? FirstNonEmpty(string[]? values) =>
        values?.Select(NonEmpty).FirstOrDefault(value => value is not null);

    private static string? NonEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
