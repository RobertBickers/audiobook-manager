using AudiobookOrganizer;
using Xunit;

namespace AudiobookOrganizer.Tests;

public sealed class NameNormalizerTests
{
    [Theory]
    [InlineData("Thing:blah", "Thing - blah")]
    [InlineData("thing- blah", "thing - blah")]
    [InlineData("thing -blah", "thing - blah")]
    [InlineData("A-Train", "A-Train")]
    [InlineData("Title?.", "Title-")]
    public void NormalizeSegment_makes_names_portable_and_consistent(string input, string expected)
    {
        Assert.Equal(expected, NameNormalizer.NormalizeSegment(input));
    }

    [Fact]
    public void BuildDestinationPath_sanitizes_metadata_and_file_name()
    {
        var metadata = new AudiobookMetadata("Author: Name", "A Series", "Book- Title");
        var path = Organizer.BuildDestinationPath("/output", metadata, "chapter: one.mp3");

        Assert.Equal(
            Path.Combine("/output", "Author - Name", "A Series", "Book - Title", "chapter - one.mp3"),
            path);
    }

    [Theory]
    [InlineData("J. R. R. Tolkien", "J. R. R. Tolkien")]
    [InlineData("J R.R. Tolkien", "J. R. R. Tolkien")]
    [InlineData("JRR Tolkien", "JRR Tolkien")]
    public void NormalizeAuthorName_standardizes_separated_initials(string input, string expected)
    {
        Assert.Equal(expected, NameNormalizer.NormalizeAuthorName(input));
    }
}
