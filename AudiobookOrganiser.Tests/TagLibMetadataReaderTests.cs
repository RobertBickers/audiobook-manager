using AudiobookOrganiser;
using FluentAssertions;
using NUnit.Framework;

namespace AudiobookOrganiser.Tests;

[TestFixture]
public sealed class TagLibMetadataReaderTests
{
    [Test]
    public void Read_WaveContainsPerformerAlbumAndGrouping_ReturnsAudiobookMetadata()
    {
        using var context = new TestContext(new TagLibMetadataReader());
        var sourceFile = context.ArrangeTaggedWaveFile("tagged.wav", "Author", "Book", "Series");

        var metadata = context.MetadataReader.Read(sourceFile);

        metadata.Should().Be(new AudiobookMetadata("Author", "Series", "Book"));
    }

    [Test]
    public void Read_WaveHasNoGrouping_ReturnsMetadataWithoutSeries()
    {
        using var context = new TestContext(new TagLibMetadataReader());
        var sourceFile = context.ArrangeTaggedWaveFile("tagged.wav", "Author", "Book", null);

        var metadata = context.MetadataReader.Read(sourceFile);

        metadata.Should().Be(new AudiobookMetadata("Author", null, "Book"));
    }
}
