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
        Assert.Equal(DomainFixtures.PublishedAt, version.CreatedAt);
    }

    [Fact]
    public void Create_PaddedName_StoresItTrimmed()
    {
        var profile = StyleProfile.Create(ProjectId.New(), new Slug("watercolor-1996"), "  Watercolor 1996  ");

        Assert.Equal("Watercolor 1996", profile.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => StyleProfile.Create(ProjectId.New(), new Slug("watercolor-1996"), name));
    }

    [Fact]
    public void TryPublishVersion_NextNumber_Publishes()
    {
        var profile = DomainFixtures.PublishedProfile();

        var publication = profile.TryPublishVersion(2, DomainFixtures.Content(), DomainFixtures.PublishedAt);

        Assert.Equal(VersionPublication.Published, publication);
        Assert.NotNull(profile.FindVersion(2));
    }

    [Fact]
    public void TryPublishVersion_StoredNumberSameContent_ReturnsAlreadyStored()
    {
        var profile = DomainFixtures.PublishedProfile();

        var publication = profile.TryPublishVersion(1, DomainFixtures.Content(), DomainFixtures.PublishedAt);

        Assert.Equal(VersionPublication.AlreadyStored, publication);
        Assert.Single(profile.Versions);
    }

    [Fact]
    public void TryPublishVersion_StoredNumberOtherContent_ReturnsContentConflict()
    {
        var profile = DomainFixtures.PublishedProfile();
        var changed = new StyleProfileContent(
            DomainFixtures.OriginalPrompt,
            [new StyleSection("Linework", "Thin ink outlines.")],
            DomainFixtures.Content().Palette);

        var publication = profile.TryPublishVersion(1, changed, DomainFixtures.PublishedAt);

        Assert.Equal(VersionPublication.ContentConflict, publication);
        Assert.Single(profile.Versions);
    }

    [Fact]
    public void TryPublishVersion_SkippedNumber_ReturnsOutOfSequence()
    {
        var profile = DomainFixtures.PublishedProfile();

        var publication = profile.TryPublishVersion(3, DomainFixtures.Content(), DomainFixtures.PublishedAt);

        Assert.Equal(VersionPublication.OutOfSequence, publication);
        Assert.Single(profile.Versions);
    }

    public static TheoryData<StyleProfileContent> ChangedContents
    {
        get
        {
            var content = DomainFixtures.Content();

            return new()
            {
                new StyleProfileContent(content.OriginalPrompt + "\n\nKeep it quiet.", content.PermanentSections, content.Palette),
                new StyleProfileContent(content.OriginalPrompt, [content.PermanentSections[0]], content.Palette),
                new StyleProfileContent(content.OriginalPrompt, content.PermanentSections, [.. content.Palette, new PaletteColor("Moss", hex: null)]),
            };
        }
    }

    [Theory]
    [MemberData(nameof(ChangedContents))]
    public void Holds_ContentChangedInOnePart_ReturnsFalse(StyleProfileContent content)
    {
        var version = DomainFixtures.PublishedProfile().Versions[0];

        var holds = version.Holds(content);

        Assert.False(holds);
    }

    [Fact]
    public void Holds_SameContent_ReturnsTrue()
    {
        var version = DomainFixtures.PublishedProfile().Versions[0];

        var holds = version.Holds(DomainFixtures.Content());

        Assert.True(holds);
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
