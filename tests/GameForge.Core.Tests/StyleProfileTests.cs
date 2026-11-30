using GameForge.Core.Common;
using GameForge.Core.Projects;
using GameForge.Core.Styles;

namespace GameForge.Core.Tests;

public sealed class StyleProfileTests
{
    [Fact]
    public void PublishVersion_FirstVersion_HashesOriginalPrompt()
    {
        var profile = StyleProfile.Create(ProjectId.New(), new Slug("watercolor-1996"), "Watercolor 1996");

        var version = profile.PublishVersion(1, DomainFixtures.Content(), DomainFixtures.PublishedAt);

        Assert.Equal(Sha256Hash.OfText(DomainFixtures.OriginalPrompt), version.SourceSha256);
        Assert.Equal(DomainFixtures.OriginalPrompt, version.OriginalPrompt);
        Assert.Equal(profile.Id, version.StyleProfileId);
    }

    [Fact]
    public void PublishVersion_SecondVersion_KeepsFirstUnchanged()
    {
        var profile = DomainFixtures.PublishedProfile();
        var first = profile.Versions[0];

        profile.PublishVersion(2, DomainFixtures.Content(), DomainFixtures.PublishedAt);

        Assert.Equal([1, 2], profile.Versions.Select(version => version.Number));
        Assert.Same(first, profile.FindVersion(1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void PublishVersion_NumberNotNext_Throws(int number)
    {
        var profile = DomainFixtures.PublishedProfile();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => profile.PublishVersion(number, DomainFixtures.Content(), DomainFixtures.PublishedAt));
    }

    [Fact]
    public void FindVersion_UnknownNumber_ReturnsNull()
    {
        var profile = DomainFixtures.PublishedProfile();

        var version = profile.FindVersion(2);

        Assert.Null(version);
    }

    [Fact]
    public void IsInPalette_DifferentCase_MatchesColorName()
    {
        var version = DomainFixtures.PublishedProfile().Versions[0];

        var found = version.IsInPalette("slate BLUE");

        Assert.True(found);
    }

    [Fact]
    public void StyleProfileContent_SectionNotInPrompt_Throws()
    {
        StyleSection[] sections = [new StyleSection("Linework", "Thick marker outlines.")];

        Assert.Throws<ArgumentException>(
            () => new StyleProfileContent(DomainFixtures.OriginalPrompt, sections, [new PaletteColor("Ochre", hex: null)]));
    }

    [Fact]
    public void StyleProfileContent_DuplicateHeadings_Throws()
    {
        StyleSection[] sections =
        [
            new StyleSection("Linework", "Thin ink outlines."),
            new StyleSection("linework", "Thin ink outlines."),
        ];

        Assert.Throws<ArgumentException>(
            () => new StyleProfileContent(DomainFixtures.OriginalPrompt, sections, [new PaletteColor("Ochre", hex: null)]));
    }

    [Fact]
    public void StyleProfileContent_EmptyPalette_Throws()
    {
        StyleSection[] sections = [new StyleSection("Linework", "Thin ink outlines.")];

        Assert.Throws<ArgumentException>(
            () => new StyleProfileContent(DomainFixtures.OriginalPrompt, sections, []));
    }
}
