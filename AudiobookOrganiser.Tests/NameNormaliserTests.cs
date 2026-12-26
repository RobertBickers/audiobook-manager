using AudiobookOrganiser;
using FluentAssertions;
using NUnit.Framework;

namespace AudiobookOrganiser.Tests;

[TestFixture]
public sealed class NameNormaliserTests
{
    [TestCase("Thing:blah", "Thing - blah")]
    [TestCase("thing- blah", "thing - blah")]
    [TestCase("thing -blah", "thing - blah")]
    [TestCase("A-Train", "A-Train")]
    [TestCase("Title?.", "Title-")]
    public void NormaliseSegment_WhenInputHasPunctuation_ReturnsPortableName(string input, string expected)
    {
        NameNormaliser.NormaliseSegment(input).Should().Be(expected);
    }

    [Test]
    public void Build_WhenMetadataContainsSpecialCharacters_ReturnsSanitisedPath()
    {
        var metadata = new AudiobookMetadata("Author: Name", "A Series", "Book- Title");

        var path = DestinationPathBuilder.Build("/output", metadata, "chapter: one.mp3");

        path.Should().Be(Path.Combine(
            "/output",
            "Author - Name",
            "A Series",
            "Book - Title",
            "chapter - one.mp3"));
    }

    [TestCase("J. R. R. Tolkien", "J. R. R. Tolkien")]
    [TestCase("J R.R. Tolkien", "J. R. R. Tolkien")]
    [TestCase("JRR Tolkien", "JRR Tolkien")]
    public void NormaliseAuthorName_WhenInitialPunctuationVaries_ReturnsCanonicalName(
        string input,
        string expected)
    {
        NameNormaliser.NormaliseAuthorName(input).Should().Be(expected);
    }

    [Test]
    public void Build_WhenSeriesIsMissing_OmitsSeriesDirectory()
    {
        var metadata = new AudiobookMetadata("Author", null, "Book");

        var path = DestinationPathBuilder.Build("/output", metadata, "chapter.wav");

        path.Should().Be(Path.Combine("/output", "Author", "Book", "chapter.wav"));
    }
}
