namespace AudiobookOrganiser;

internal sealed class AudioFileProcessor
{
    private readonly IAudioMetadataReader _metadataReader;

    public AudioFileProcessor(IAudioMetadataReader metadataReader)
    {
        ArgumentNullException.ThrowIfNull(metadataReader);
        _metadataReader = metadataReader;
    }

    public bool TryCopy(
        string sourceFile,
        string destinationRoot,
        TextWriter output,
        TextWriter error)
    {
        AudiobookMetadata metadata;
        try
        {
            metadata = _metadataReader.Read(sourceFile);
        }
        catch (Exception exception) when (exception is TagLib.CorruptFileException
                                          or TagLib.UnsupportedFormatException
                                          or InvalidDataException
                                          or IOException
                                          or UnauthorizedAccessException)
        {
            error.WriteLine($"Skipped '{sourceFile}': {exception.Message}");
            return false;
        }

        string destinationFile;
        try
        {
            destinationFile = DestinationPathBuilder.Build(destinationRoot, metadata, Path.GetFileName(sourceFile));
            Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or IOException)
        {
            error.WriteLine($"Skipped '{sourceFile}': {exception.Message}");
            return false;
        }

        if (File.Exists(destinationFile) || Directory.Exists(destinationFile))
        {
            error.WriteLine($"Skipped '{sourceFile}': destination already exists: {destinationFile}");
            return false;
        }

        try
        {
            File.Copy(sourceFile, destinationFile, overwrite: false);
            output.WriteLine($"Copied: {destinationFile}");
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"Skipped '{sourceFile}': {exception.Message}");
            return false;
        }
    }
}
