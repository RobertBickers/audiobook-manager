using AudiobookOrganiser;
using Xunit;

namespace AudiobookOrganiser.Tests;

public sealed class OrganiserTests
{
    [Fact]
    public void Run_rejects_a_destination_inside_the_source()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var destination = Path.Combine(source, "organized");
        Directory.CreateDirectory(source);

        try
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                new Organiser().Run(source, destination, TextWriter.Null, TextWriter.Null));

            Assert.Contains("cannot be inside", exception.Message);
            Assert.False(Directory.Exists(destination));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Run_skips_unreadable_audio_without_changing_the_source()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(source);
        var audioFile = Path.Combine(source, "not-audio.mp3");
        var originalContent = "not an audio file";
        File.WriteAllText(audioFile, originalContent);
        using var errors = new StringWriter();

        try
        {
            var result = new Organiser().Run(source, destination, TextWriter.Null, errors);

            Assert.Equal(1, result);
            Assert.Equal(originalContent, File.ReadAllText(audioFile));
            Assert.Contains("Skipped", errors.ToString());
            Assert.False(Directory.Exists(destination));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Run_copies_tagged_audio_into_author_series_book_folders()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(source);
        var audioFile = Path.Combine(source, "chapter.wav");
        CreateTaggedWaveFile(audioFile);
        var originalContent = File.ReadAllBytes(audioFile);
        using var output = new StringWriter();
        using var errors = new StringWriter();

        try
        {
            var result = new Organiser().Run(source, destination, output, errors);
            var copiedFile = Path.Combine(destination, "Author", "Series", "Book", "chapter.wav");

            Assert.True(result == 0, $"Expected successful copy. Errors: {errors}");
            Assert.True(File.Exists(copiedFile));
            Assert.Equal(originalContent, File.ReadAllBytes(audioFile));
            Assert.Equal(originalContent, File.ReadAllBytes(copiedFile));
            Assert.Empty(errors.ToString());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Run_does_not_overwrite_an_existing_destination_file()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(source);
        var audioFile = Path.Combine(source, "chapter.wav");
        CreateTaggedWaveFile(audioFile);
        var originalContent = File.ReadAllBytes(audioFile);
        var existingFile = Path.Combine(destination, "Author", "Series", "Book", "chapter.wav");
        Directory.CreateDirectory(Path.GetDirectoryName(existingFile)!);
        File.WriteAllText(existingFile, "keep existing output");
        using var errors = new StringWriter();

        try
        {
            var result = new Organiser().Run(source, destination, TextWriter.Null, errors);

            Assert.Equal(1, result);
            Assert.Equal("keep existing output", File.ReadAllText(existingFile));
            Assert.Equal(originalContent, File.ReadAllBytes(audioFile));
            Assert.Contains("destination already exists", errors.ToString());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Run_omits_series_folder_when_series_metadata_is_missing()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(source);
        CreateTaggedWaveFile(Path.Combine(source, "chapter.wav"), grouping: null);

        try
        {
            var result = new Organiser().Run(source, destination, TextWriter.Null, TextWriter.Null);

            Assert.Equal(0, result);
            Assert.True(File.Exists(Path.Combine(destination, "Author", "Book", "chapter.wav")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Run_groups_punctuation_variants_of_the_same_author()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(source);
        CreateTaggedWaveFile(Path.Combine(source, "chapter-one.wav"), author: "J. R. R. Tolkien");
        CreateTaggedWaveFile(Path.Combine(source, "chapter-two.wav"), author: "J R.R. Tolkien");

        try
        {
            var result = new Organiser().Run(source, destination, TextWriter.Null, TextWriter.Null);
            var canonicalAuthorFolder = Path.Combine(destination, "J. R. R. Tolkien", "Series", "Book");

            Assert.Equal(0, result);
            Assert.True(File.Exists(Path.Combine(canonicalAuthorFolder, "chapter-one.wav")));
            Assert.True(File.Exists(Path.Combine(canonicalAuthorFolder, "chapter-two.wav")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void CreateTaggedWaveFile(string path, string? grouping = "Series", string author = "Author")
    {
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

        using var audioFile = TagLib.File.Create(path);
        audioFile.Tag.Performers = [author];
        audioFile.Tag.Album = "Book";
        if (grouping is not null)
        {
            audioFile.Tag.Grouping = grouping;
        }

        audioFile.Save();
    }
}
