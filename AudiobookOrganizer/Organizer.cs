namespace AudiobookOrganizer;

public sealed class Organizer
{
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".aac", ".aif", ".aiff", ".ape", ".flac", ".m4a", ".m4b", ".mp3",
        ".mpc", ".oga", ".ogg", ".opus", ".wav", ".wma"
    };

    public int Run(string sourceDirectory, string destinationDirectory, TextWriter output, TextWriter error)
    {
        var source = Path.GetFullPath(sourceDirectory);
        var destination = Path.GetFullPath(destinationDirectory);

        if (!Directory.Exists(source))
        {
            throw new DirectoryNotFoundException($"Source directory not found: {source}");
        }

        if (IsSameOrChild(source, destination))
        {
            throw new ArgumentException("The destination directory cannot be inside the source directory.");
        }

        var copied = 0;
        var skipped = 0;
        var audioFiles = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Where(path => AudioExtensions.Contains(Path.GetExtension(path)));

        foreach (var sourceFile in audioFiles)
        {
            AudiobookMetadata metadata;
            try
            {
                metadata = MetadataReader.Read(sourceFile);
            }
            catch (Exception exception) when (exception is TagLib.CorruptFileException
                                               or TagLib.UnsupportedFormatException
                                               or InvalidDataException
                                               or IOException
                                               or UnauthorizedAccessException)
            {
                error.WriteLine($"Skipped '{sourceFile}': {exception.Message}");
                skipped++;
                continue;
            }

            string destinationFile;
            try
            {
                destinationFile = BuildDestinationPath(destination, metadata, Path.GetFileName(sourceFile));
                Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
            }
            catch (Exception exception) when (exception is InvalidDataException or ArgumentException or IOException)
            {
                error.WriteLine($"Skipped '{sourceFile}': {exception.Message}");
                skipped++;
                continue;
            }

            if (File.Exists(destinationFile) || Directory.Exists(destinationFile))
            {
                error.WriteLine($"Skipped '{sourceFile}': destination already exists: {destinationFile}");
                skipped++;
                continue;
            }

            try
            {
                File.Copy(sourceFile, destinationFile, overwrite: false);
                output.WriteLine($"Copied: {destinationFile}");
                copied++;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                error.WriteLine($"Skipped '{sourceFile}': {exception.Message}");
                skipped++;
            }
        }

        output.WriteLine($"Finished. Copied {copied} file(s); skipped {skipped} file(s).");
        return skipped == 0 ? 0 : 1;
    }

    public static string BuildDestinationPath(string destinationRoot, AudiobookMetadata metadata, string sourceFileName)
    {
        var author = NameNormalizer.NormalizeAuthorName(metadata.Author);
        var book = NameNormalizer.NormalizeSegment(metadata.Book);
        var fileName = NameNormalizer.NormalizeFileName(sourceFileName);
        return string.IsNullOrWhiteSpace(metadata.Series)
            ? Path.Combine(destinationRoot, author, book, fileName)
            : Path.Combine(destinationRoot, author, NameNormalizer.NormalizeSegment(metadata.Series), book, fileName);
    }

    private static bool IsSameOrChild(string parent, string candidate)
    {
        var relativePath = Path.GetRelativePath(parent, candidate);
        return relativePath == "."
               || (!Path.IsPathRooted(relativePath)
                   && relativePath != ".."
                   && !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }
}
