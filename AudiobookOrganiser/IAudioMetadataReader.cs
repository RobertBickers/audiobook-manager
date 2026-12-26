namespace AudiobookOrganiser;

public interface IAudioMetadataReader
{
    AudiobookMetadata Read(string filePath);
}
