using AudiobookOrganiser;

namespace AudiobookOrganiser.Tests;

internal sealed class TestContext : IDisposable
{
    private readonly FakeAudioMetadataReader? _fakeMetadataReader;
    private readonly string _testRoot;
    private readonly Organiser _organiser;

    public TestContext(IAudioMetadataReader? metadataReader = null)
    {
        _testRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        SourceDirectory = Path.Combine(_testRoot, "source");
        DestinationDirectory = Path.Combine(_testRoot, "destination");
        Directory.CreateDirectory(SourceDirectory);

        MetadataReader = metadataReader ?? new FakeAudioMetadataReader();
        _fakeMetadataReader = MetadataReader as FakeAudioMetadataReader;
        _organiser = new Organiser(MetadataReader);
        Output = new StringWriter();
        Error = new StringWriter();
    }

    public string SourceDirectory { get; }

    public string DestinationDirectory { get; }

    public IAudioMetadataReader MetadataReader { get; }

    public StringWriter Output { get; }

    public StringWriter Error { get; }

    public string ArrangeAudioFile(string fileName, AudiobookMetadata metadata, string contents = "audio contents")
    {
        var path = WriteSourceFile(fileName, contents);
        RequireFakeReader().Add(path, metadata);
        return path;
    }

    public string ArrangeUnreadableAudioFile(string fileName, string contents = "unreadable audio")
    {
        var path = WriteSourceFile(fileName, contents);
        RequireFakeReader().AddFailure(path, new InvalidDataException("Audio metadata is invalid."));
        return path;
    }

    public string ArrangeTaggedWaveFile(string fileName, string author, string book, string? series)
    {
        var path = WriteWaveFile(fileName);
        using var audioFile = TagLib.File.Create(path);
        audioFile.Tag.Performers = [author];
        audioFile.Tag.Album = book;
        if (series is not null)
        {
            audioFile.Tag.Grouping = series;
        }

        audioFile.Save();
        return path;
    }

    public string ArrangeExistingDestinationFile(
        AudiobookMetadata metadata,
        string fileName,
        string contents)
    {
        var path = GetDestinationPath(metadata, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
        return path;
    }

    public string GetSourcePath(string fileName) => Path.Combine(SourceDirectory, fileName);

    public string GetDestinationPath(AudiobookMetadata metadata, string fileName) =>
        DestinationPathBuilder.Build(DestinationDirectory, metadata, fileName);

    public OrganisingResult Act(string? destinationDirectory = null) =>
        _organiser.Run(SourceDirectory, destinationDirectory ?? DestinationDirectory, Output, Error);

    public void Dispose()
    {
        Output.Dispose();
        Error.Dispose();
        Directory.Delete(_testRoot, recursive: true);
    }

    private string WriteSourceFile(string fileName, string contents)
    {
        var path = GetSourcePath(fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
        return path;
    }

    private string WriteWaveFile(string fileName)
    {
        var path = GetSourcePath(fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using (var stream = File.Create(path))
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write("RIFF"u8);
            writer.Write(38);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(8000);
            writer.Write(16000);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(2);
            writer.Write((short)0);
        }

        return path;
    }

    private FakeAudioMetadataReader RequireFakeReader() =>
        _fakeMetadataReader ?? throw new InvalidOperationException("This context uses a real metadata reader.");

    private sealed class FakeAudioMetadataReader : IAudioMetadataReader
    {
        private readonly Dictionary<string, Func<AudiobookMetadata>> _metadataByPath = new(StringComparer.Ordinal);

        public AudiobookMetadata Read(string filePath)
        {
            if (!_metadataByPath.TryGetValue(filePath, out var readMetadata))
            {
                throw new InvalidDataException($"No metadata arranged for '{filePath}'.");
            }

            return readMetadata();
        }

        public void Add(string filePath, AudiobookMetadata metadata) =>
            _metadataByPath[filePath] = () => metadata;

        public void AddFailure(string filePath, Exception exception) =>
            _metadataByPath[filePath] = () => throw exception;
    }
}
