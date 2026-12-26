namespace AudiobookOrganiser;

public static class DestinationPathBuilder
{
    public static string Build(string destinationRoot, AudiobookMetadata metadata, string sourceFileName)
    {
        var author = NameNormaliser.NormaliseAuthorName(metadata.Author);
        var book = NameNormaliser.NormaliseSegment(metadata.Book);
        var fileName = NameNormaliser.NormaliseFileName(sourceFileName);

        return string.IsNullOrWhiteSpace(metadata.Series)
            ? Path.Combine(destinationRoot, author, book, fileName)
            : Path.Combine(
                destinationRoot,
                author,
                NameNormaliser.NormaliseSegment(metadata.Series),
                book,
                fileName);
    }
}
