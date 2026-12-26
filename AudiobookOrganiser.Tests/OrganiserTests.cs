using AudiobookOrganiser;
using FluentAssertions;
using NUnit.Framework;

namespace AudiobookOrganiser.Tests;

[TestFixture]
public sealed class OrganiserTests
{
    private static readonly AudiobookMetadata SeriesBook = new("Author", "Series", "Book");

    [Test]
    public void Run_DestinationIsInsideSource_ThrowsArgumentException()
    {
        using var context = new TestContext();
        var destination = Path.Combine(context.SourceDirectory, "organised");

        Action act = () => context.Act(destination);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*destination directory cannot be inside the source directory*");
        Directory.Exists(destination).Should().BeFalse();
    }

    [Test]
    public void Run_MetadataIsUnreadable_SkipsFileAndLeavesSourceUntouched()
    {
        using var context = new TestContext();
        var sourceFile = context.ArrangeUnreadableAudioFile("unreadable.mp3", "source bytes");

        var result = context.Act();

        result.ExitCode.Should().Be(1);
        result.Copied.Should().Be(0);
        result.Skipped.Should().Be(1);
        File.ReadAllText(sourceFile).Should().Be("source bytes");
        context.Error.ToString().Should().Contain("Skipped");
        Directory.Exists(context.DestinationDirectory).Should().BeFalse();
    }

    [Test]
    public void Run_AudioMetadataIncludesSeries_CopiesIntoAuthorSeriesBookFolders()
    {
        using var context = new TestContext();
        const string sourceContents = "original audio bytes";
        var sourceFile = context.ArrangeAudioFile("chapter.wav", SeriesBook, sourceContents);
        var destinationFile = context.GetDestinationPath(SeriesBook, "chapter.wav");

        var result = context.Act();

        result.ExitCode.Should().Be(0);
        result.Copied.Should().Be(1);
        result.Skipped.Should().Be(0);
        File.ReadAllText(sourceFile).Should().Be(sourceContents);
        File.ReadAllText(destinationFile).Should().Be(sourceContents);
        context.Error.ToString().Should().BeEmpty();
    }

    [Test]
    public void Run_DestinationFileAlreadyExists_DoesNotOverwriteIt()
    {
        using var context = new TestContext();
        context.ArrangeAudioFile("chapter.wav", SeriesBook);
        var destinationFile = context.ArrangeExistingDestinationFile(
            SeriesBook,
            "chapter.wav",
            "existing destination");

        var result = context.Act();

        result.Copied.Should().Be(0);
        result.Skipped.Should().Be(1);
        File.ReadAllText(destinationFile).Should().Be("existing destination");
        context.Error.ToString().Should().Contain("destination already exists");
    }

    [Test]
    public void Run_SeriesMetadataIsMissing_OmitsSeriesDirectory()
    {
        using var context = new TestContext();
        var standaloneBook = new AudiobookMetadata("Author", null, "Book");
        context.ArrangeAudioFile("chapter.wav", standaloneBook);

        var result = context.Act();
        var destinationFile = context.GetDestinationPath(standaloneBook, "chapter.wav");

        result.Copied.Should().Be(1);
        File.Exists(destinationFile).Should().BeTrue();
        Directory.Exists(Path.Combine(context.DestinationDirectory, "Author", "Standalone")).Should().BeFalse();
    }

    [Test]
    public void Run_AuthorInitialPunctuationDiffers_GroupsFilesUnderCanonicalAuthorFolder()
    {
        using var context = new TestContext();
        context.ArrangeAudioFile("chapter-one.wav", new AudiobookMetadata("J. R. R. Tolkien", "Series", "Book"));
        context.ArrangeAudioFile("chapter-two.wav", new AudiobookMetadata("J R.R. Tolkien", "Series", "Book"));

        var result = context.Act();
        var authorFolder = Path.Combine(
            context.DestinationDirectory,
            "J. R. R. Tolkien",
            "Series",
            "Book");

        result.Copied.Should().Be(2);
        File.Exists(Path.Combine(authorFolder, "chapter-one.wav")).Should().BeTrue();
        File.Exists(Path.Combine(authorFolder, "chapter-two.wav")).Should().BeTrue();
    }
}
