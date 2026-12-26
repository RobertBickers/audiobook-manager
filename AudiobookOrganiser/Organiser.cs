namespace AudiobookOrganiser;

public sealed class Organiser
{
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".aac", ".aif", ".aiff", ".ape", ".flac", ".m4a", ".m4b", ".mp3",
        ".mpc", ".oga", ".ogg", ".opus", ".wav", ".wma"
    };

    private readonly AudioFileProcessor _fileProcessor;

    public Organiser(IAudioMetadataReader metadataReader)
    {
        _fileProcessor = new AudioFileProcessor(metadataReader);
    }

    public OrganisingResult Run(string sourceDirectory, string destinationDirectory, TextWriter output, TextWriter error)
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
            .Where(IsSupportedAudioFile);

        foreach (var sourceFile in audioFiles)
        {
            if (_fileProcessor.TryCopy(sourceFile, destination, output, error))
            {
                copied++;
            }
            else
            {
                skipped++;
            }
        }

        output.WriteLine($"Finished. Copied {copied} file(s); skipped {skipped} file(s).");
        return new OrganisingResult(copied, skipped);
    }

    private static bool IsSupportedAudioFile(string path) =>
        AudioExtensions.Contains(Path.GetExtension(path));

    private static bool IsSameOrChild(string parent, string candidate)
    {
        var relativePath = Path.GetRelativePath(parent, candidate);
        return relativePath == "."
               || (!Path.IsPathRooted(relativePath)
                   && relativePath != ".."
                   && !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }
}
